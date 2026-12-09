BEGIN;

ALTER TABLE public.reclamacion
    ADD COLUMN IF NOT EXISTS adjunto_nombre_original character varying(255),
    ADD COLUMN IF NOT EXISTS adjunto_nombre_almacenado character varying(255),
    ADD COLUMN IF NOT EXISTS adjunto_ruta_relativa character varying(1000),
    ADD COLUMN IF NOT EXISTS adjunto_tipo_contenido character varying(100),
    ADD COLUMN IF NOT EXISTS adjunto_tamano bigint,
    ADD COLUMN IF NOT EXISTS adjunto_hash_sha256 character varying(64);

DO $$
BEGIN
    IF NOT EXISTS (
        SELECT 1 FROM pg_constraint WHERE conname = 'ck_reclamacion_adjunto_tamano'
    ) THEN
        ALTER TABLE public.reclamacion
            ADD CONSTRAINT ck_reclamacion_adjunto_tamano
            CHECK (adjunto_tamano IS NULL OR adjunto_tamano > 0);
    END IF;
END $$;

COMMIT;

-- Script manual e idempotente. La aplicación NO lo ejecuta automáticamente.
