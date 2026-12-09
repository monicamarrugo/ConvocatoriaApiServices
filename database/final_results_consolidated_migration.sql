-- Run after stage_results_migration.sql and consolidated stage act migrations.
-- Safe to rerun when new calls have been configured.
BEGIN;
INSERT INTO public.tipo_etapa
    (codigo, nombre, descripcion, requiere_decision, requiere_puntaje, requiere_acta)
VALUES ('RESULTADOS_FINALES', 'Resultados finales',
    'Consolidación de hoja de vida (60%) y competencias académicas (40%).', true, true, false)
ON CONFLICT (codigo) DO NOTHING;

INSERT INTO public.convocatoria_etapa
    (codigo_convocatoria, codigo_tipo_etapa, orden, fecha_inicio, fecha_fin, activa)
SELECT codigo_convocatoria, 'RESULTADOS_FINALES', 5, fecha_inicio, fecha_fin, false
FROM public.convocatoria_etapa source
WHERE source.codigo_tipo_etapa = 'COMPETENCIAS_ACADEMICAS'
ON CONFLICT (codigo_convocatoria, codigo_tipo_etapa) DO NOTHING;
COMMIT;
