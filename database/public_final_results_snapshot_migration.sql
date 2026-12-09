-- Preserve the numerical results associated with each uploaded final-results PDF.
-- Existing documents remain unchanged; upload a new PDF to enable their personal detail.
ALTER TABLE public.documento_publicacion_etapa
    ADD COLUMN IF NOT EXISTS resultados_finales_json jsonb NULL;
