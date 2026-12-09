-- Ejecutar antes de publicar la API, con respaldo previo y ON_ERROR_STOP=1.
BEGIN;
ALTER TABLE rectificacion_resultado_etapa
 ADD COLUMN IF NOT EXISTS evaluacion_original_json text,
 ADD COLUMN IF NOT EXISTS evaluacion_corregida_json text;
ALTER TABLE acta_consolidada_etapa
 ADD COLUMN IF NOT EXISTS es_definitiva boolean NOT NULL DEFAULT false;
COMMIT;
