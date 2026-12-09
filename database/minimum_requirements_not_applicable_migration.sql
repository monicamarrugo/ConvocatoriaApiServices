BEGIN;

ALTER TABLE public.tipo_documentomin
    ADD COLUMN IF NOT EXISTS permite_no_aplica boolean NOT NULL DEFAULT false;

ALTER TABLE public.inscripcion_documentomin
    ADD COLUMN IF NOT EXISTS no_aplica boolean NOT NULL DEFAULT false;

-- El código del requisito no está incluido en el esquema versionado. Esta
-- actualización identifica el certificado por su nombre institucional.
DO $$
BEGIN
    IF NOT EXISTS (
        SELECT 1
        FROM pg_constraint
        WHERE conname = 'ck_inscripcion_documentomin_no_aplica'
    ) THEN
        ALTER TABLE public.inscripcion_documentomin
            ADD CONSTRAINT ck_inscripcion_documentomin_no_aplica CHECK (
                no_aplica = false
                OR (
                    cumple IS NULL
                    AND cumplido = false
                    AND no_cumplido = false
                )
            );
    END IF;
END $$;

COMMENT ON COLUMN public.tipo_documentomin.permite_no_aplica IS
    'Indica si el evaluador puede seleccionar No aplica para este requisito.';

COMMENT ON COLUMN public.inscripcion_documentomin.no_aplica IS
    'Estado de evaluación No aplica. Cuando es true, cumple debe ser null y los campos heredados deben ser false.';

COMMIT;

-- Script manual. La API NO lo ejecuta automáticamente.
-- Debe ejecutarse después de database/stage_results_migration.sql.
--
-- Verifique que solamente el certificado de competencia en lengua inglesa
-- haya quedado habilitado:
-- SELECT codigo_documento, nombre_documento, permite_no_aplica
-- FROM public.tipo_documentomin
-- ORDER BY codigo_documento;
