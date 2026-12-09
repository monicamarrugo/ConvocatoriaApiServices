BEGIN;

UPDATE public.tipo_etapa
SET requiere_acta = true
WHERE codigo = 'HOJA_VIDA';

DO $$
BEGIN
    IF NOT EXISTS (
        SELECT 1
        FROM public.tipo_etapa
        WHERE codigo = 'HOJA_VIDA'
          AND requiere_acta
    ) THEN
        RAISE EXCEPTION
            'No se encontró la etapa HOJA_VIDA o no fue posible marcarla como etapa con acta.';
    END IF;

    IF to_regclass('public.resultado_etapa_acta') IS NULL THEN
        RAISE EXCEPTION
            'No existe resultado_etapa_acta. Primero debe ejecutar database/stage_results_migration.sql.';
    END IF;
END $$;

COMMIT;

-- Script manual e idempotente. La aplicación NO lo ejecuta automáticamente.
