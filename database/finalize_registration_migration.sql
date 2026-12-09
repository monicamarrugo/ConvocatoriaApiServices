BEGIN;

ALTER TABLE public.tipo_documento
    ADD COLUMN IF NOT EXISTS obligatorio boolean NOT NULL DEFAULT false;

ALTER TABLE public.inscripcion_convocatoria
    ADD COLUMN IF NOT EXISTS finalizada boolean NOT NULL DEFAULT false;

ALTER TABLE public.correo_envio
    DROP CONSTRAINT IF EXISTS ck_correo_envio_tipo;

ALTER TABLE public.correo_envio
    ADD CONSTRAINT ck_correo_envio_tipo CHECK (
        tipo_correo IN (
            'REGISTRO_INSCRIPCION',
            'CIERRE_SESION_DOCUMENTOS',
            'FINALIZACION_INSCRIPCION'
        )
    );

COMMENT ON COLUMN public.tipo_documento.obligatorio IS
    'Indica si el tipo documental debe estar cargado antes de finalizar una inscripción.';

COMMENT ON COLUMN public.inscripcion_convocatoria.finalizada IS
    'Indica que el aspirante presionó Finalizar inscripción.';

COMMIT;

-- Después de ejecutar este script, configure los tipos obligatorios desde pgAdmin.
-- Sustituya los códigos de ejemplo por los códigos reales definidos por el cliente:
-- UPDATE public.tipo_documento
-- SET obligatorio = true
-- WHERE codigo IN ('COD1', 'COD2');
