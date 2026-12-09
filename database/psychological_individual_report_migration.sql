CREATE TABLE IF NOT EXISTS public.informe_psicologico (
    codigo_inscripcion varchar(100) PRIMARY KEY REFERENCES public.inscripcion_convocatoria(codigo),
    nombre_original varchar(255) NOT NULL,
    ruta_relativa varchar(1000) NOT NULL,
    tamano bigint NOT NULL CHECK (tamano > 0),
    hash_sha256 varchar(64) NOT NULL,
    usuario_carga_id uuid NOT NULL REFERENCES public.usuario(id),
    fecha_carga timestamptz NOT NULL
);
