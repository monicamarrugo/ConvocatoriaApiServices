-- Normalize the shared stage title in existing installations.
UPDATE public.tipo_etapa
SET nombre = 'Estudio y valoración de hoja de vida'
WHERE codigo = 'HOJA_VIDA'
  AND nombre IS DISTINCT FROM 'Estudio y valoración de hoja de vida';
