-- Update the fourth minimum requirement, shared by the evaluation view and generated act.
UPDATE public.tipo_documentomin
SET nombre_documento = 'Experiencia docente universitaria. Mínimo un (1) año de experiencia desarrollada en instituciones de Educación Superior debidamente reconocidas por las autoridades competentes. Para el caso específico de docentes de programas a distancia, el año de experiencia docente deberá ser acreditada en la metodología a distancia y/o virtual en educación superior.'
WHERE codigo_documento = 'CED';
