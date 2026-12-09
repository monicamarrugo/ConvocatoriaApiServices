\set ON_ERROR_STOP on

-- Corrección de dependencias de la publicación 20261110-111229.
-- Es seguro volver a ejecutar este archivo.
BEGIN;

ALTER TABLE public.documento_publicacion_etapa
    ADD COLUMN IF NOT EXISTS resultados_finales_json jsonb NULL;

ALTER TABLE public.rectificacion_resultado_etapa
    ADD COLUMN IF NOT EXISTS evaluacion_original_json text,
    ADD COLUMN IF NOT EXISTS evaluacion_corregida_json text;

ALTER TABLE public.acta_consolidada_etapa
    ADD COLUMN IF NOT EXISTS es_definitiva boolean NOT NULL DEFAULT false;

INSERT INTO public.tipo_etapa
    (codigo, nombre, descripcion, requiere_decision, requiere_puntaje, requiere_acta)
VALUES (
    'RESULTADOS_FINALES',
    'Resultados finales',
    'Consolidación de hoja de vida (60%) y competencias académicas (40%).',
    true,
    true,
    false
)
ON CONFLICT (codigo) DO NOTHING;

INSERT INTO public.convocatoria_etapa
    (codigo_convocatoria, codigo_tipo_etapa, orden, fecha_inicio, fecha_fin, activa)
SELECT
    source.codigo_convocatoria,
    'RESULTADOS_FINALES',
    5,
    source.fecha_inicio,
    source.fecha_fin,
    false
FROM public.convocatoria_etapa source
WHERE source.codigo_tipo_etapa = 'COMPETENCIAS_ACADEMICAS'
ON CONFLICT (codigo_convocatoria, codigo_tipo_etapa) DO NOTHING;

COMMIT;

SELECT
    EXISTS (
        SELECT 1
        FROM information_schema.columns
        WHERE table_schema = 'public'
          AND table_name = 'documento_publicacion_etapa'
          AND column_name = 'resultados_finales_json'
    ) AS columna_resultados_finales_json,
    EXISTS (
        SELECT 1
        FROM public.tipo_etapa
        WHERE codigo = 'RESULTADOS_FINALES'
    ) AS tipo_resultados_finales,
    (
        SELECT count(*)
        FROM public.convocatoria_etapa
        WHERE codigo_tipo_etapa = 'RESULTADOS_FINALES'
    ) AS convocatorias_con_etapa_final;

