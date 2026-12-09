-- LIMPIEZA DE UN ASPIRANTE DE PRUEBA EN TODAS LAS CONVOCATORIAS
-- SQL normal para pgAdmin o psql. Leer eliminar_aspirante_prueba.md.
-- Por defecto SOLO CONSULTA. No ejecutado sobre la base de uso real.
-- Respalde la BD y los uploads. Detenga la API durante la ejecución definitiva.
BEGIN;
SET LOCAL lock_timeout = '10s';
SET LOCAL statement_timeout = '120s';
CREATE TEMP TABLE cleanup_options ON COMMIT DROP AS SELECT
    'REEMPLAZAR_IDENTIFICACION'::text AS identificacion,
    false AS ejecutar,
    false AS retirar_documentos_compartidos;

CREATE TEMP TABLE target_person ON COMMIT DROP AS
SELECT p.* FROM public.participante p JOIN cleanup_options o ON p.identificacion = o.identificacion;
DO $$ BEGIN
 IF (SELECT count(*) FROM target_person) <> 1 THEN
  RAISE EXCEPTION 'La identificación debe corresponder exactamente a un aspirante. No se ha eliminado nada.';
 END IF;
 IF EXISTS (SELECT 1 FROM public.usuario u JOIN target_person p ON u.identificacion_participante=p.identificacion) THEN
  RAISE EXCEPTION 'El aspirante está vinculado a un usuario del sistema. Revisar manualmente para no borrar cuentas de comisión o administrador.';
 END IF;
END $$;
CREATE TEMP TABLE target_registration ON COMMIT DROP AS
SELECT i.* FROM public.inscripcion_convocatoria i JOIN target_person p ON p.identificacion=i.identificacion_participante;
CREATE TEMP TABLE affected_stages ON COMMIT DROP AS
SELECT e.id FROM public.convocatoria_etapa e WHERE e.codigo_convocatoria IN (SELECT codigo_convocatoria FROM target_registration);
-- PDF externos: no hay un índice fiable de los aspirantes incluidos en cada archivo.
-- Se consideran todas las versiones de publicaciones de esas convocatorias.
CREATE TEMP TABLE affected_publications ON COMMIT DROP AS
SELECT * FROM public.documento_publicacion_etapa WHERE convocatoria_etapa_id IN (SELECT id FROM affected_stages);
CREATE TEMP TABLE affected_acts ON COMMIT DROP AS
SELECT a.* FROM public.acta_consolidada_etapa a WHERE a.id IN (
 SELECT acta_consolidada_etapa_id FROM public.acta_consolidada_etapa_detalle
 WHERE codigo_inscripcion IN (SELECT codigo FROM target_registration)
 OR identificacion IN (SELECT identificacion FROM target_person));

-- Guardar/exportar este manifiesto ANTES de ejecutar el borrado definitivo.
CREATE TEMP TABLE cleanup_files (raiz text, ruta text, compartido boolean) ON COMMIT DROP;
INSERT INTO cleanup_files
SELECT 'CustomProperties:DirUploads', 'DocumentosConvocatoria/' || d.codigo_inscripcion || '/' || d.contenido, false
FROM public.documento d WHERE d.codigo_inscripcion IN (SELECT codigo FROM target_registration)
UNION ALL SELECT 'StageDocuments:ResultActsDirectory',a.ruta_relativa,false FROM public.resultado_etapa_acta a
 JOIN public.resultado_etapa r ON r.id=a.resultado_etapa_id WHERE r.codigo_inscripcion IN (SELECT codigo FROM target_registration)
UNION ALL SELECT 'StageDocuments:ResultActsDirectory',a.ruta_relativa,false FROM public.evaluacion_competencia_acta a
 JOIN public.evaluacion_competencia e ON e.id=a.evaluacion_id WHERE e.codigo_inscripcion IN (SELECT codigo FROM target_registration)
UNION ALL SELECT 'StageDocuments:ResultActsDirectory',ruta_relativa,false FROM public.informe_psicologico WHERE codigo_inscripcion IN (SELECT codigo FROM target_registration)
UNION ALL SELECT 'StageDocuments:ClaimResponsesDirectory',adjunto_ruta_relativa,false FROM public.reclamacion WHERE codigo_inscripcion IN (SELECT codigo FROM target_registration)
UNION ALL SELECT 'StageDocuments:ClaimResponsesDirectory',a.ruta_relativa,false FROM public.respuesta_reclamacion a
 JOIN public.reclamacion r ON r.id=a.reclamacion_id WHERE r.codigo_inscripcion IN (SELECT codigo FROM target_registration)
UNION ALL SELECT 'StageDocuments:ConsolidatedActsDirectory',ruta_generada,true FROM affected_acts
UNION ALL SELECT 'StageDocuments:ConsolidatedActsDirectory',ruta_firmada,true FROM affected_acts
UNION ALL SELECT 'StageDocuments:PublishedResultsDirectory',ruta_relativa,true FROM affected_publications;
DELETE FROM cleanup_files WHERE ruta IS NULL OR btrim(ruta)='';
SELECT identificacion,nombres,apellidos FROM target_person;
SELECT codigo,codigo_convocatoria,codigo_perfil FROM target_registration ORDER BY codigo;
SELECT DISTINCT raiz,ruta,compartido FROM cleanup_files ORDER BY compartido,raiz,ruta;
SELECT 'inscripciones' AS concepto,count(*) AS cantidad FROM target_registration
UNION ALL SELECT 'resultados',count(*) FROM public.resultado_etapa WHERE codigo_inscripcion IN (SELECT codigo FROM target_registration)
UNION ALL SELECT 'reclamaciones',count(*) FROM public.reclamacion WHERE codigo_inscripcion IN (SELECT codigo FROM target_registration)
UNION ALL SELECT 'actas consolidadas compartidas',count(*) FROM affected_acts
UNION ALL SELECT 'versiones de PDF publicados compartidos',count(*) FROM affected_publications;

DO $$ BEGIN
 IF NOT (SELECT ejecutar FROM cleanup_options) THEN
  RAISE NOTICE 'VISTA PREVIA: no se eliminó ningún dato. Exporte el manifiesto de archivos.';
  RETURN;
 END IF;
 IF NOT (SELECT retirar_documentos_compartidos FROM cleanup_options)
 AND (EXISTS (SELECT 1 FROM affected_acts) OR EXISTS (SELECT 1 FROM affected_publications)) THEN
  RAISE EXCEPTION 'Hay documentos compartidos. Revise la vista previa. Para retirarlos explícitamente use retirar_documentos_compartidos=true; deberán regenerarse.';
 END IF;
 -- Retirar publicaciones completas evita conservar PDF o snapshots con el aspirante.
 DELETE FROM public.documento_publicacion_etapa WHERE id IN (SELECT id FROM affected_publications);
 UPDATE public.convocatoria_etapa SET resultados_publicados=false, fecha_publicacion=NULL,
 resultados_posteriores_publicados=false, fecha_publicacion_posteriores=NULL
 WHERE id IN (SELECT convocatoria_etapa_id FROM affected_publications);
 DELETE FROM public.acta_consolidada_etapa WHERE id IN (SELECT id FROM affected_acts);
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


 DELETE FROM public.participante WHERE identificacion IN (SELECT identificacion FROM target_person);
 -- Verificación de todas las tablas con referencias lógicas a inscripciones.
 IF EXISTS (SELECT 1 FROM public.inscripcion_convocatoria WHERE codigo IN (SELECT codigo FROM target_registration))
 OR EXISTS (SELECT 1 FROM public.participante WHERE identificacion IN (SELECT identificacion FROM target_person)) THEN
  RAISE EXCEPTION 'Quedan datos del aspirante; se revierte la transacción.';
 END IF;
 RAISE NOTICE 'Datos individuales eliminados. Falta limpiar archivos físicos del manifiesto y revisar archivos históricos sin referencia.';
END $$;
SELECT CASE WHEN ejecutar THEN 'ELIMINACIÓN EN BD COMPLETADA' ELSE 'SOLO VISTA PREVIA' END AS estado FROM cleanup_options;
COMMIT;
