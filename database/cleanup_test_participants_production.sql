\set ON_ERROR_STOP on

BEGIN;

DO $$
DECLARE
    participant_count integer;
    registration_count integer;
    call_count integer;
BEGIN
    SELECT count(*) INTO participant_count FROM public.participante;
    SELECT count(*) INTO registration_count FROM public.inscripcion_convocatoria;
    SELECT count(*) INTO call_count FROM public.convocatoria;

    IF participant_count <> 18 OR registration_count <> 18 OR call_count <> 1 THEN
        RAISE EXCEPTION
            'Limpieza cancelada. Se esperaban 18 participantes, 18 inscripciones y 1 convocatoria; se encontraron %, % y %.',
            participant_count, registration_count, call_count;
    END IF;
END $$;

CREATE TEMP TABLE cleanup_registrations ON COMMIT DROP AS
SELECT codigo, identificacion_participante, codigo_convocatoria
FROM public.inscripcion_convocatoria;

CREATE UNIQUE INDEX ON cleanup_registrations (codigo);
CREATE INDEX ON cleanup_registrations (identificacion_participante);
CREATE INDEX ON cleanup_registrations (codigo_convocatoria);

CREATE TEMP TABLE cleanup_invariants ON COMMIT DROP AS
SELECT
    (SELECT count(*) FROM public.convocatoria) AS convocatorias,
    (SELECT count(*) FROM public.convocatoria_etapa) AS etapas,
    (SELECT count(*) FROM public.usuario) AS usuarios,
    (SELECT count(*) FROM public.rol) AS roles,
    (SELECT count(*) FROM public.usuario_rol) AS usuarios_roles,
    (SELECT count(*) FROM public.rubrica_hoja_vida) AS rubricas_hoja_vida,
    (SELECT count(*) FROM public.rubrica_hoja_vida_aspecto) AS aspectos_hoja_vida,
    (SELECT count(*) FROM public.rubrica_hoja_vida_categoria) AS categorias_hoja_vida,
    (SELECT count(*) FROM public.rubrica_hoja_vida_criterio) AS criterios_hoja_vida,
    (SELECT count(*) FROM public.rubrica_competencia_academica) AS rubricas_competencia,
    (SELECT count(*) FROM public.rubrica_competencia_academica_item) AS items_competencia,
    (SELECT count(*) FROM public.perfil) AS perfiles,
    (SELECT count(*) FROM public.comision_convocatoria) AS comisiones;

-- Documentos y auditorías globales generados durante las pruebas de esta convocatoria.
DELETE FROM public.acta_consolidada_etapa
WHERE convocatoria_etapa_id IN (
    SELECT etapa.id
    FROM public.convocatoria_etapa etapa
    JOIN (SELECT DISTINCT codigo_convocatoria FROM cleanup_registrations) registro
      ON registro.codigo_convocatoria = etapa.codigo_convocatoria
);

DELETE FROM public.documento_publicacion_etapa
WHERE convocatoria_etapa_id IN (
    SELECT etapa.id
    FROM public.convocatoria_etapa etapa
    JOIN (SELECT DISTINCT codigo_convocatoria FROM cleanup_registrations) registro
      ON registro.codigo_convocatoria = etapa.codigo_convocatoria
);

DELETE FROM public.auditoria_publicacion_etapa
WHERE convocatoria_etapa_id IN (
    SELECT etapa.id
    FROM public.convocatoria_etapa etapa
    JOIN (SELECT DISTINCT codigo_convocatoria FROM cleanup_registrations) registro
      ON registro.codigo_convocatoria = etapa.codigo_convocatoria
);

-- Rectificaciones y reclamaciones.
DELETE FROM public.rectificacion_resultado_etapa
WHERE reclamacion_id IN (
        SELECT id FROM public.reclamacion
        WHERE codigo_inscripcion IN (SELECT codigo FROM cleanup_registrations)
    )
   OR resultado_etapa_id IN (
        SELECT id FROM public.resultado_etapa
        WHERE codigo_inscripcion IN (SELECT codigo FROM cleanup_registrations)
    );

DELETE FROM public.autorizacion_rectificacion_resultado
WHERE reclamacion_id IN (
    SELECT id FROM public.reclamacion
    WHERE codigo_inscripcion IN (SELECT codigo FROM cleanup_registrations)
);

DELETE FROM public.respuesta_reclamacion
WHERE reclamacion_id IN (
    SELECT id FROM public.reclamacion
    WHERE codigo_inscripcion IN (SELECT codigo FROM cleanup_registrations)
);

DELETE FROM public.reclamacion
WHERE codigo_inscripcion IN (SELECT codigo FROM cleanup_registrations);

-- Resultados por etapa y actas individuales. Las actas se eliminan por cascada.
DELETE FROM public.resultado_etapa
WHERE codigo_inscripcion IN (SELECT codigo FROM cleanup_registrations);

-- Evaluación de hoja de vida. Sus detalles y campos se eliminan por cascada.
DELETE FROM public.evaluacion_hoja_vida
WHERE codigo_inscripcion IN (SELECT codigo FROM cleanup_registrations);

-- Evaluaciones de competencias académicas, detalle, acta y consolidado.
DELETE FROM public.evaluacion_competencia_acta
WHERE evaluacion_id IN (
    SELECT id FROM public.evaluacion_competencia
    WHERE codigo_inscripcion IN (SELECT codigo FROM cleanup_registrations)
);

DELETE FROM public.detalle_evaluacion
WHERE "id_evaluacionCompetencia" IN (
    SELECT id FROM public.evaluacion_competencia
    WHERE codigo_inscripcion IN (SELECT codigo FROM cleanup_registrations)
);

DELETE FROM public.evaluacion_competencia
WHERE codigo_inscripcion IN (SELECT codigo FROM cleanup_registrations);

DELETE FROM public.evaluacion_competencia_consolidado
WHERE codigo_inscripcion IN (SELECT codigo FROM cleanup_registrations);

-- Tablas de evaluaciones heredadas y prueba psicológica.
-- La tabla heredada contiene además una prueba huérfana de ensayos anteriores.
DELETE FROM public.prueba_academica;

DELETE FROM public.informe_psicologico
WHERE codigo_inscripcion IN (SELECT codigo FROM cleanup_registrations);

-- Requisitos mínimos, documentos y trazabilidad de correo.
DELETE FROM public.inscripcion_documentomin
WHERE codigo_inscripcion IN (SELECT codigo FROM cleanup_registrations);

DELETE FROM public.documento
WHERE codigo_inscripcion IN (SELECT codigo FROM cleanup_registrations);

-- La trazabilidad contiene además un código de inscripción eliminado durante pruebas previas.
DELETE FROM public.correo_envio;

-- Los tokens corresponden a sesiones de prueba; se conservan los usuarios.
DELETE FROM public.refresh_token;

-- Los avisos actuales fueron confirmados como datos de prueba.
DELETE FROM public.aviso;

-- Evita referencias lógicas desde un usuario conservado hacia un participante eliminado.
UPDATE public.usuario
SET identificacion_participante = NULL
WHERE identificacion_participante IN (
    SELECT identificacion_participante FROM cleanup_registrations
);

DELETE FROM public.inscripcion_convocatoria
WHERE codigo IN (SELECT codigo FROM cleanup_registrations);

DELETE FROM public.participante
WHERE identificacion IN (
    SELECT identificacion_participante FROM cleanup_registrations
);

DO $$
DECLARE
    before_counts cleanup_invariants%ROWTYPE;
BEGIN
    SELECT * INTO before_counts FROM cleanup_invariants;

    IF EXISTS (SELECT 1 FROM public.participante)
       OR EXISTS (SELECT 1 FROM public.inscripcion_convocatoria)
       OR EXISTS (SELECT 1 FROM public.documento)
       OR EXISTS (SELECT 1 FROM public.inscripcion_documentomin)
       OR EXISTS (SELECT 1 FROM public.resultado_etapa)
       OR EXISTS (SELECT 1 FROM public.reclamacion)
       OR EXISTS (SELECT 1 FROM public.evaluacion_hoja_vida)
       OR EXISTS (SELECT 1 FROM public.evaluacion_competencia)
       OR EXISTS (SELECT 1 FROM public.evaluacion_competencia_consolidado)
       OR EXISTS (SELECT 1 FROM public.informe_psicologico)
       OR EXISTS (SELECT 1 FROM public.prueba_academica)
       OR EXISTS (SELECT 1 FROM public.correo_envio)
       OR EXISTS (SELECT 1 FROM public.aviso) THEN
        RAISE EXCEPTION 'Limpieza incompleta: aún existen datos transaccionales de prueba.';
    END IF;

    IF before_counts.convocatorias <> (SELECT count(*) FROM public.convocatoria)
       OR before_counts.etapas <> (SELECT count(*) FROM public.convocatoria_etapa)
       OR before_counts.usuarios <> (SELECT count(*) FROM public.usuario)
       OR before_counts.roles <> (SELECT count(*) FROM public.rol)
       OR before_counts.usuarios_roles <> (SELECT count(*) FROM public.usuario_rol)
       OR before_counts.rubricas_hoja_vida <> (SELECT count(*) FROM public.rubrica_hoja_vida)
       OR before_counts.aspectos_hoja_vida <> (SELECT count(*) FROM public.rubrica_hoja_vida_aspecto)
       OR before_counts.categorias_hoja_vida <> (SELECT count(*) FROM public.rubrica_hoja_vida_categoria)
       OR before_counts.criterios_hoja_vida <> (SELECT count(*) FROM public.rubrica_hoja_vida_criterio)
       OR before_counts.rubricas_competencia <> (SELECT count(*) FROM public.rubrica_competencia_academica)
       OR before_counts.items_competencia <> (SELECT count(*) FROM public.rubrica_competencia_academica_item)
       OR before_counts.perfiles <> (SELECT count(*) FROM public.perfil)
       OR before_counts.comisiones <> (SELECT count(*) FROM public.comision_convocatoria) THEN
        RAISE EXCEPTION 'Limpieza cancelada: se detectó una modificación en datos de configuración.';
    END IF;
END $$;

SELECT
    (SELECT count(*) FROM public.convocatoria) AS convocatorias_conservadas,
    (SELECT count(*) FROM public.convocatoria_etapa) AS etapas_conservadas,
    (SELECT count(*) FROM public.usuario) AS usuarios_conservados,
    (SELECT count(*) FROM public.rol) AS roles_conservados,
    (SELECT count(*) FROM public.participante) AS participantes_restantes,
    (SELECT count(*) FROM public.inscripcion_convocatoria) AS inscripciones_restantes,
    (SELECT count(*) FROM public.aviso) AS avisos_restantes;

COMMIT;
