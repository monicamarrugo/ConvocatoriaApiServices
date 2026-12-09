BEGIN;

ALTER TABLE public.reclamacion
    DROP CONSTRAINT IF EXISTS ck_reclamacion_sentido_respuesta;

UPDATE public.reclamacion
SET sentido_respuesta = 'PROSPERA'
WHERE sentido_respuesta = 'PROSPERA_PARCIALMENTE';

ALTER TABLE public.reclamacion
    ADD CONSTRAINT ck_reclamacion_sentido_respuesta
    CHECK (
        sentido_respuesta IS NULL
        OR sentido_respuesta IN ('PROSPERA', 'NO_PROSPERA')
    );

COMMENT ON COLUMN public.reclamacion.sentido_respuesta IS
    'Sentido oficial de la respuesta: PROSPERA o NO_PROSPERA.';

COMMENT ON TABLE public.autorizacion_rectificacion_resultado IS
    'Autorización individual y de un solo uso emitida por el Comité Central para rectificar un resultado por reclamación que prospera.';

COMMIT;

-- Script manual e idempotente. La aplicación NO lo ejecuta automáticamente.
