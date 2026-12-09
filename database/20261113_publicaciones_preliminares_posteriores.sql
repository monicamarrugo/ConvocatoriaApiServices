-- Respaldo previo. Requiere 20261110_reclamaciones_detalle_definitivas.sql.
BEGIN;
ALTER TABLE convocatoria_etapa
 ADD COLUMN IF NOT EXISTS resultados_posteriores_publicados boolean NOT NULL DEFAULT false,
 ADD COLUMN IF NOT EXISTS fecha_publicacion_posteriores timestamptz;
ALTER TABLE documento_publicacion_etapa
 ADD COLUMN IF NOT EXISTS es_posterior_reclamaciones boolean NOT NULL DEFAULT false;
-- Los documentos actuales conservan archivo, publicación y versión como preliminares.
DROP INDEX IF EXISTS ux_documento_publicacion_etapa_activo;
DROP INDEX IF EXISTS "IX_documento_publicacion_etapa_convocatoria_etapa_id";
CREATE UNIQUE INDEX IF NOT EXISTS ux_documento_publicacion_etapa_activo_tipo
 ON documento_publicacion_etapa(convocatoria_etapa_id, es_posterior_reclamaciones) WHERE activo = true;
COMMIT;
