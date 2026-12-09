-- Elimina una inscripción y sus datos transaccionales asociados usando su código.
-- Conserva convocatorias, etapas, usuarios, roles, perfiles, comisiones y rúbricas.
--
-- Ejecución con psql (reemplace CODIGO_INSCRIPCION por el valor real):
-- psql -h localhost -p 5432 -U postgres -W -d udc_convocatoria \
--   -v "registration_code=CODIGO_INSCRIPCION" -v "confirm_delete=on" \
--   -f "delete_registration_by_code.sql"
--
-- Seguridad:
--   * Toda la operación se ejecuta en una transacción.
--   * Se cancela si el código no identifica exactamente una inscripción.
--   * Se cancela si la inscripción tiene resultados publicados.
--   * Requiere confirm_delete=on de forma explícita.
--   * Si la inscripción pertenece a un acta consolidada, el acta se elimina porque
--     deja de ser válida y deberá generarse nuevamente.
--   * No elimina archivos físicos almacenados en el servidor.

\set ON_ERROR_STOP on

\if :{?registration_code}
\else
    \echo 'ERROR: debe indicar -v registration_code=CODIGO_INSCRIPCION'
    \quit 2
\endif

\if :{?confirm_delete}
\else
    \echo 'ERROR: debe confirmar la eliminación con -v confirm_delete=on'
    \quit 3
\endif

\if :confirm_delete
\else
    \echo 'ERROR: confirm_delete debe tener el valor on'
    \quit 4
\endif

BEGIN;

CREATE TEMP TABLE target_registration ON COMMIT DROP AS
SELECT
    inscripcion.codigo,
    inscripcion.identificacion_participante,
    inscripcion.codigo_convocatoria,
    participante.nombres,
    participante.apellidos
FROM public.inscripcion_convocatoria inscripcion
JOIN public.participante participante
  ON participante.identificacion = inscripcion.identificacion_participante
WHERE btrim(inscripcion.codigo) = btrim(:'registration_code');

DO $$
DECLARE
    target_count integer;
BEGIN
    SELECT count(*) INTO target_count FROM target_registration;
    IF target_count <> 1 THEN
        RAISE EXCEPTION
            'Eliminación cancelada: el código debe identificar exactamente una inscripción; coincidencias encontradas: %.',
            target_count;
    END IF;

    IF EXISTS (
        SELECT 1
        FROM public.resultado_etapa resultado
        JOIN public.convocatoria_etapa etapa
          ON etapa.id = resultado.convocatoria_etapa_id
        WHERE resultado.codigo_inscripcion IN (SELECT codigo FROM target_registration)
          AND etapa.resultados_publicados
    ) THEN
        RAISE EXCEPTION
            'Eliminación cancelada: la inscripción tiene resultados publicados. Retire la publicación antes de eliminarla.';
    END IF;
END $$;

SELECT
    codigo AS codigo_a_eliminar,
    identificacion_participante,
    btrim(concat_ws(' ', nombres, apellidos)) AS participante
FROM target_registration;

CREATE TEMP TABLE preserved_counts ON COMMIT DROP AS
SELECT
    (SELECT count(*) FROM public.convocatoria) AS convocatorias,
    (SELECT count(*) FROM public.convocatoria_etapa) AS etapas,
    (SELECT count(*) FROM public.usuario) AS usuarios,
    (SELECT count(*) FROM public.rol) AS roles,
    (SELECT count(*) FROM public.usuario_rol) AS usuarios_roles,
    (SELECT count(*) FROM public.perfil) AS perfiles,
    (SELECT count(*) FROM public.comision_convocatoria) AS comisiones,
    (SELECT count(*) FROM public.rubrica_hoja_vida) AS rubricas_hoja_vida,
    (SELECT count(*) FROM public.rubrica_competencia_academica) AS rubricas_competencia;

-- Un acta consolidada que incluya esta inscripción deja de ser válida.
DELETE FROM public.acta_consolidada_etapa
WHERE id IN (
    SELECT DISTINCT detalle.acta_consolidada_etapa_id
    FROM public.acta_consolidada_etapa_detalle detalle
    WHERE detalle.codigo_inscripcion IN (SELECT codigo FROM target_registration)
       OR detalle.resultado_etapa_id IN (
            SELECT id
            FROM public.resultado_etapa
            WHERE codigo_inscripcion IN (SELECT codigo FROM target_registration)
       )
);

-- Reclamaciones, respuestas, autorizaciones y rectificaciones.
DELETE FROM public.rectificacion_resultado_etapa
WHERE reclamacion_id IN (
        SELECT id FROM public.reclamacion
        WHERE codigo_inscripcion IN (SELECT codigo FROM target_registration)
    )
   OR resultado_etapa_id IN (
        SELECT id FROM public.resultado_etapa
        WHERE codigo_inscripcion IN (SELECT codigo FROM target_registration)
    );

DELETE FROM public.autorizacion_rectificacion_resultado
WHERE reclamacion_id IN (
    SELECT id FROM public.reclamacion
    WHERE codigo_inscripcion IN (SELECT codigo FROM target_registration)
);

DELETE FROM public.respuesta_reclamacion
WHERE reclamacion_id IN (
    SELECT id FROM public.reclamacion
    WHERE codigo_inscripcion IN (SELECT codigo FROM target_registration)
);

DELETE FROM public.reclamacion
WHERE codigo_inscripcion IN (SELECT codigo FROM target_registration);

-- Resultados y actas individuales de etapa. resultado_etapa_acta usa cascada.
DELETE FROM public.resultado_etapa
WHERE codigo_inscripcion IN (SELECT codigo FROM target_registration);

-- Evaluación de hoja de vida; sus detalles y campos usan cascada.
DELETE FROM public.evaluacion_hoja_vida
WHERE codigo_inscripcion IN (SELECT codigo FROM target_registration);

-- Competencias académicas.
DELETE FROM public.evaluacion_competencia_acta
WHERE evaluacion_id IN (
    SELECT id FROM public.evaluacion_competencia
    WHERE codigo_inscripcion IN (SELECT codigo FROM target_registration)
);

DELETE FROM public.detalle_evaluacion
WHERE "id_evaluacionCompetencia" IN (
    SELECT id FROM public.evaluacion_competencia
    WHERE codigo_inscripcion IN (SELECT codigo FROM target_registration)
);

DELETE FROM public.evaluacion_competencia
WHERE codigo_inscripcion IN (SELECT codigo FROM target_registration);

DELETE FROM public.evaluacion_competencia_consolidado
WHERE codigo_inscripcion IN (SELECT codigo FROM target_registration);

-- Prueba psicológica y tabla académica heredada.
DELETE FROM public.informe_psicologico
WHERE codigo_inscripcion IN (SELECT codigo FROM target_registration);

DELETE FROM public.prueba_academica
WHERE codigoinscripcion IN (SELECT codigo FROM target_registration);

-- Requisitos, documentos y trazabilidad de correo.
DELETE FROM public.inscripcion_documentomin
WHERE codigo_inscripcion IN (SELECT codigo FROM target_registration);

DELETE FROM public.documento
WHERE codigo_inscripcion IN (SELECT codigo FROM target_registration);

DELETE FROM public.correo_envio
WHERE codigo_inscripcion IN (SELECT codigo FROM target_registration);

DELETE FROM public.inscripcion_convocatoria
WHERE codigo IN (SELECT codigo FROM target_registration);

-- El participante se conserva si tiene otra inscripción en cualquier convocatoria.
UPDATE public.usuario usuario
SET identificacion_participante = NULL
WHERE usuario.identificacion_participante IN (
        SELECT identificacion_participante FROM target_registration
    )
  AND NOT EXISTS (
        SELECT 1
        FROM public.inscripcion_convocatoria restante
        WHERE restante.identificacion_participante = usuario.identificacion_participante
    );

DELETE FROM public.participante participante
WHERE participante.identificacion IN (
        SELECT identificacion_participante FROM target_registration
    )
  AND NOT EXISTS (
        SELECT 1
        FROM public.inscripcion_convocatoria restante
        WHERE restante.identificacion_participante = participante.identificacion
    );

DO $$
DECLARE
    preserved preserved_counts%ROWTYPE;
BEGIN
    SELECT * INTO preserved FROM preserved_counts;

    IF EXISTS (
        SELECT 1 FROM public.inscripcion_convocatoria
        WHERE codigo IN (SELECT codigo FROM target_registration)
    )
       OR EXISTS (
        SELECT 1 FROM public.documento
        WHERE codigo_inscripcion IN (SELECT codigo FROM target_registration)
    )
       OR EXISTS (
        SELECT 1 FROM public.resultado_etapa
        WHERE codigo_inscripcion IN (SELECT codigo FROM target_registration)
    )
       OR EXISTS (
        SELECT 1 FROM public.reclamacion
        WHERE codigo_inscripcion IN (SELECT codigo FROM target_registration)
    ) THEN
        RAISE EXCEPTION 'Eliminación incompleta: aún existen registros dependientes de la inscripción.';
    END IF;

    IF preserved.convocatorias <> (SELECT count(*) FROM public.convocatoria)
       OR preserved.etapas <> (SELECT count(*) FROM public.convocatoria_etapa)
       OR preserved.usuarios <> (SELECT count(*) FROM public.usuario)
       OR preserved.roles <> (SELECT count(*) FROM public.rol)
       OR preserved.usuarios_roles <> (SELECT count(*) FROM public.usuario_rol)
       OR preserved.perfiles <> (SELECT count(*) FROM public.perfil)
       OR preserved.comisiones <> (SELECT count(*) FROM public.comision_convocatoria)
       OR preserved.rubricas_hoja_vida <> (SELECT count(*) FROM public.rubrica_hoja_vida)
       OR preserved.rubricas_competencia <> (SELECT count(*) FROM public.rubrica_competencia_academica) THEN
        RAISE EXCEPTION 'Eliminación cancelada: se modificaron datos de configuración protegidos.';
    END IF;
END $$;

SELECT
    target.codigo AS codigo_eliminado,
    NOT EXISTS (
        SELECT 1 FROM public.participante participante
        WHERE participante.identificacion = target.identificacion_participante
    ) AS participante_eliminado,
    (SELECT count(*) FROM public.inscripcion_convocatoria) AS inscripciones_restantes,
    (SELECT count(*) FROM public.participante) AS participantes_restantes
FROM target_registration target;

COMMIT;
