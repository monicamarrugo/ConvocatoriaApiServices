ALTER TABLE public.aviso ADD COLUMN IF NOT EXISTS nombre_archivo varchar(255);
ALTER TABLE public.aviso ADD COLUMN IF NOT EXISTS contenido_archivo bytea;
