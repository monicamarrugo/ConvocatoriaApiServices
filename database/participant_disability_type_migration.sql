BEGIN;

ALTER TABLE public.participante
    ADD COLUMN IF NOT EXISTS tipo_discapacidad character varying(60);

COMMENT ON COLUMN public.participante.tipo_discapacidad IS
    'Tipo de discapacidad declarado por el participante. Debe ser nulo cuando discapacidad es false.';

ALTER TABLE public.participante
    DROP CONSTRAINT IF EXISTS ck_participante_tipo_discapacidad;

ALTER TABLE public.participante
    ADD CONSTRAINT ck_participante_tipo_discapacidad CHECK (
        (discapacidad = false AND tipo_discapacidad IS NULL)
        OR
        (discapacidad = true AND (
            tipo_discapacidad IS NULL
            OR tipo_discapacidad IN (
                'Discapacidad física',
                'Discapacidad auditiva',
                'Discapacidad visual sordoceguera',
                'Discapacidad intelectual',
                'Discapacidad psicosocial (mental)',
                'Discapacidad múltiple'
            )
        ))
    );

COMMIT;
