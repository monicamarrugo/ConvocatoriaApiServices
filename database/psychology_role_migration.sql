BEGIN;

INSERT INTO public.rol (id, nombre, descripcion)
VALUES (
    'a5555555-5555-4555-8555-555555555555',
    'PSICOLOGIA',
    'Evaluación de la prueba psicológica'
)
ON CONFLICT (nombre) DO UPDATE SET
    descripcion = EXCLUDED.descripcion;

COMMIT;

-- Este script es manual. La aplicación NO lo ejecuta automáticamente.
