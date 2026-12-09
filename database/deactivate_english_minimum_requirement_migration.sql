BEGIN;

ALTER TABLE public.tipo_documentomin
    ADD COLUMN IF NOT EXISTS activo boolean NOT NULL DEFAULT true;

COMMENT ON COLUMN public.tipo_documentomin.activo IS
    'Controla si el requisito aparece en la verificación y en las nuevas actas de requisitos mínimos.';

UPDATE public.tipo_documentomin
SET activo = false
WHERE codigo_documento = 'CCI'
   OR lower(nombre_documento) LIKE '%lengua inglesa%'
   OR lower(nombre_documento) LIKE '%certificado%ingl%s%';

COMMIT;

-- Los resultados y actas históricas se conservan. La API omite los requisitos
-- inactivos al consultar, evaluar y generar nuevos borradores de acta.
