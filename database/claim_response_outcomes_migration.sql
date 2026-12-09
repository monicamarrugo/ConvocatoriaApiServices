BEGIN;

DO $$
BEGIN
    IF to_regclass('public.reclamacion') IS NULL THEN
        RAISE EXCEPTION
            'No existe public.reclamacion. Primero debe ejecutar database/publication_claims_migration.sql.';
    END IF;

    IF NOT EXISTS (
        SELECT 1
        FROM information_schema.columns
        WHERE table_schema = 'public'
          AND table_name = 'reclamacion'
          AND column_name = 'sentido_respuesta'
    ) THEN
        RAISE EXCEPTION
            'No existe reclamacion.sentido_respuesta. Primero debe ejecutar database/claim_result_correction_migration.sql.';
    END IF;

    IF to_regclass('public.autorizacion_rectificacion_resultado') IS NULL THEN
        RAISE EXCEPTION
            'No existe public.autorizacion_rectificacion_resultado. Primero debe ejecutar database/claim_result_correction_migration.sql.';
    END IF;
END $$;

ALTER TABLE public.reclamacion
    DROP CONSTRAINT IF EXISTS ck_reclamacion_sentido_respuesta;

ALTER TABLE public.reclamacion
    ALTER COLUMN sentido_respuesta TYPE character varying(30);

UPDATE public.reclamacion
SET sentido_respuesta = CASE sentido_respuesta
    WHEN 'FAVORABLE' THEN 'PROSPERA'
    WHEN 'NO_FAVORABLE' THEN 'NO_PROSPERA'
    ELSE sentido_respuesta
END
WHERE sentido_respuesta IN ('FAVORABLE', 'NO_FAVORABLE');

DO $$
BEGIN
    IF EXISTS (
        SELECT 1
        FROM public.reclamacion
        WHERE sentido_respuesta IS NOT NULL
          AND sentido_respuesta NOT IN (
              'PROSPERA', 'NO_PROSPERA'
          )
    ) THEN
        RAISE EXCEPTION
            'Existen sentidos de respuesta no reconocidos en public.reclamacion.';
    END IF;
END $$;

ALTER TABLE public.reclamacion
    ADD CONSTRAINT ck_reclamacion_sentido_respuesta
    CHECK (
        sentido_respuesta IS NULL
        OR sentido_respuesta IN (
            'PROSPERA', 'NO_PROSPERA'
        )
    );

COMMENT ON COLUMN public.reclamacion.sentido_respuesta IS
    'Sentido oficial de la respuesta: PROSPERA o NO_PROSPERA.';

COMMENT ON TABLE public.autorizacion_rectificacion_resultado IS
    'Autorizacion individual y de un solo uso emitida por el Comite Central para rectificar un resultado por reclamacion que prospera.';

COMMIT;

-- Script manual e idempotente. La aplicacion NO lo ejecuta automaticamente.
