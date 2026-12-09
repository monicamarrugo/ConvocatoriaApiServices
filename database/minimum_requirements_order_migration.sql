BEGIN;

ALTER TABLE public.tipo_documentomin
    ADD COLUMN IF NOT EXISTS orden integer;

-- Conserva cualquier orden configurado previamente y asigna consecutivos a
-- los registros que todavía no lo tengan. En la primera ejecución el orden
-- inicial corresponde al código del requisito.
WITH current_max AS (
    SELECT COALESCE(MAX(orden), 0) AS value
    FROM public.tipo_documentomin
),
pending AS (
    SELECT
        codigo_documento,
        ROW_NUMBER() OVER (ORDER BY codigo_documento) AS row_number
    FROM public.tipo_documentomin
    WHERE orden IS NULL
)
UPDATE public.tipo_documentomin AS document_type
SET orden = current_max.value + pending.row_number
FROM pending
CROSS JOIN current_max
WHERE document_type.codigo_documento = pending.codigo_documento;

ALTER TABLE public.tipo_documentomin
    ALTER COLUMN orden SET NOT NULL;

CREATE UNIQUE INDEX IF NOT EXISTS ux_tipo_documentomin_orden
    ON public.tipo_documentomin(orden);

DO $$
BEGIN
    IF NOT EXISTS (
        SELECT 1
        FROM pg_constraint
        WHERE conname = 'ck_tipo_documentomin_orden_positivo'
    ) THEN
        ALTER TABLE public.tipo_documentomin
            ADD CONSTRAINT ck_tipo_documentomin_orden_positivo
            CHECK (orden > 0);
    END IF;
END $$;

COMMENT ON COLUMN public.tipo_documentomin.orden IS
    'Posición única y positiva usada para mostrar los requisitos mínimos en la interfaz y el acta.';

COMMIT;

-- Script manual. La API NO lo ejecuta automáticamente.
-- Ajuste posteriormente los valores según el orden institucional requerido:
--
-- UPDATE public.tipo_documentomin SET orden = 1 WHERE codigo_documento = 'CODIGO_1';
--
-- Si intercambia dos posiciones existentes, use temporalmente valores que no
-- estén ocupados para respetar el índice único.
--
-- Verificación:
-- SELECT codigo_documento, nombre_documento, orden
-- FROM public.tipo_documentomin
-- ORDER BY orden, codigo_documento;
