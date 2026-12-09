BEGIN;

-- Actualiza la rúbrica institucional de hoja de vida al formato v2 sin cambiar
-- las llaves usadas por evaluaciones existentes.
UPDATE public.rubrica_hoja_vida
SET version = 2,
    nombre = 'Formato institucional de estudio y valoración de hoja de vida v2',
    puntaje_minimo = 70
WHERE codigo = 'HV_INSTITUCIONAL_2026_V1';

UPDATE public.rubrica_hoja_vida_categoria categoria
SET nombre = '2. Nivel de inglés',
    cantidad_maxima_productos = 6
FROM public.rubrica_hoja_vida_aspecto aspecto
JOIN public.rubrica_hoja_vida rubrica ON rubrica.id = aspecto.rubrica_id
WHERE categoria.aspecto_id = aspecto.id
  AND rubrica.codigo = 'HV_INSTITUCIONAL_2026_V1'
  AND categoria.codigo = 'DOCENCIA_NIVEL_INGLES';

-- Libera las posiciones 1 a 6 antes de insertar B2 y C1. La restricción única
-- (categoria_id, orden) se valida fila por fila en PostgreSQL, por lo que los
-- criterios existentes deben moverse primero a un rango temporal.
UPDATE public.rubrica_hoja_vida_criterio criterio
SET orden = criterio.orden + 100
FROM public.rubrica_hoja_vida_categoria categoria
JOIN public.rubrica_hoja_vida_aspecto aspecto ON aspecto.id = categoria.aspecto_id
JOIN public.rubrica_hoja_vida rubrica ON rubrica.id = aspecto.rubrica_id
WHERE criterio.categoria_id = categoria.id
  AND rubrica.codigo = 'HV_INSTITUCIONAL_2026_V1'
  AND categoria.codigo = 'DOCENCIA_NIVEL_INGLES';

UPDATE public.rubrica_hoja_vida_criterio criterio
SET nombre = '2.1. Nivel B1 según pruebas estipuladas en el Acuerdo',
    orden = 1,
    puntaje_por_producto = 3.00
FROM public.rubrica_hoja_vida_categoria categoria
JOIN public.rubrica_hoja_vida_aspecto aspecto ON aspecto.id = categoria.aspecto_id
JOIN public.rubrica_hoja_vida rubrica ON rubrica.id = aspecto.rubrica_id
WHERE criterio.categoria_id = categoria.id
  AND rubrica.codigo = 'HV_INSTITUCIONAL_2026_V1'
  AND categoria.codigo = 'DOCENCIA_NIVEL_INGLES'
  AND criterio.codigo = 'INGLES_B1';

INSERT INTO public.rubrica_hoja_vida_criterio
    (categoria_id, codigo, nombre, orden, puntaje_por_producto)
SELECT categoria.id, datos.codigo, datos.nombre, datos.orden, datos.puntaje
FROM public.rubrica_hoja_vida rubrica
JOIN public.rubrica_hoja_vida_aspecto aspecto ON aspecto.rubrica_id = rubrica.id
JOIN public.rubrica_hoja_vida_categoria categoria ON categoria.aspecto_id = aspecto.id
CROSS JOIN (VALUES
    ('INGLES_B2', '2.2. Nivel B2 según pruebas estipuladas en el Acuerdo', 2, 5.00),
    ('INGLES_C1_SUPERIOR', '2.3. Nivel C1 o superior según pruebas estipuladas en el Acuerdo', 3, 7.00)
) AS datos(codigo, nombre, orden, puntaje)
WHERE rubrica.codigo = 'HV_INSTITUCIONAL_2026_V1'
  AND categoria.codigo = 'DOCENCIA_NIVEL_INGLES'
ON CONFLICT (categoria_id, codigo) DO UPDATE SET
    nombre = EXCLUDED.nombre,
    orden = EXCLUDED.orden,
    puntaje_por_producto = EXCLUDED.puntaje_por_producto;

-- B2 y C1 usan la misma lista institucional de pruebas configurada para B1.
-- Este bloque requiere que resume_criterion_fields_migration.sql ya haya sido aplicado.
DO $$
BEGIN
    IF to_regclass('public.rubrica_hoja_vida_criterio_campo') IS NULL THEN
        RAISE EXCEPTION
            'Primero debe ejecutar database/resume_criterion_fields_migration.sql.';
    END IF;
END $$;

INSERT INTO public.rubrica_hoja_vida_criterio_campo
    (criterio_id, codigo, etiqueta, tipo, requerido, orden, texto_ayuda,
     reemplaza_nombre_producto, activo)
SELECT criterio.id,
       'PRUEBA_INGLES',
       'Prueba de inglés aprobada',
       'LISTA',
       true,
       1,
       'Seleccione la prueba de inglés acreditada por el aspirante.',
       true,
       true
FROM public.rubrica_hoja_vida rubrica
JOIN public.rubrica_hoja_vida_aspecto aspecto ON aspecto.rubrica_id = rubrica.id
JOIN public.rubrica_hoja_vida_categoria categoria ON categoria.aspecto_id = aspecto.id
JOIN public.rubrica_hoja_vida_criterio criterio ON criterio.categoria_id = categoria.id
WHERE rubrica.codigo = 'HV_INSTITUCIONAL_2026_V1'
  AND categoria.codigo = 'DOCENCIA_NIVEL_INGLES'
  AND criterio.codigo IN ('INGLES_B2', 'INGLES_C1_SUPERIOR')
ON CONFLICT (criterio_id, codigo) DO UPDATE SET
    etiqueta = EXCLUDED.etiqueta,
    tipo = EXCLUDED.tipo,
    requerido = EXCLUDED.requerido,
    orden = EXCLUDED.orden,
    texto_ayuda = EXCLUDED.texto_ayuda,
    reemplaza_nombre_producto = EXCLUDED.reemplaza_nombre_producto,
    activo = EXCLUDED.activo;

INSERT INTO public.rubrica_hoja_vida_criterio_campo_opcion
    (campo_id, codigo, nombre, orden, activa)
SELECT campo.id, datos.codigo, datos.nombre, datos.orden, true
FROM public.rubrica_hoja_vida_criterio_campo campo
JOIN public.rubrica_hoja_vida_criterio criterio ON criterio.id = campo.criterio_id
JOIN public.rubrica_hoja_vida_categoria categoria ON categoria.id = criterio.categoria_id
JOIN public.rubrica_hoja_vida_aspecto aspecto ON aspecto.id = categoria.aspecto_id
JOIN public.rubrica_hoja_vida rubrica ON rubrica.id = aspecto.rubrica_id
CROSS JOIN (VALUES
    ('CAMBRIDGE_ENGLISH_QUALIFICATIONS', 'Cambridge English Qualifications', 1),
    ('MET', 'MET (Michigan English Test)', 2),
    ('TOEFL_PBT', 'TOEFL PBT (Paper-Based Test)', 3),
    ('TOEFL_IBT', 'TOEFL iBT (Internet-Based Test)', 4),
    ('TOEFL_CBT', 'TOEFL CBT (Computer-Based Test)', 5),
    ('TOEFL_ITP', 'TOEFL ITP (Institutional Testing Program)', 6),
    ('TOEIC', 'TOEIC (Test of English for International Communication)', 7),
    ('IELTS', 'IELTS (International English Language Testing System)', 8),
    ('PEARSON_ENGLISH_INTERNATIONAL_CERTIFICATE_GENERAL',
     'Pearson English International Certificate General', 9),
    ('PEARSON_ENGLISH_BENCHMARK_TEST', 'Pearson English Benchmark Test', 10)
) AS datos(codigo, nombre, orden)
WHERE rubrica.codigo = 'HV_INSTITUCIONAL_2026_V1'
  AND categoria.codigo = 'DOCENCIA_NIVEL_INGLES'
  AND criterio.codigo IN ('INGLES_B2', 'INGLES_C1_SUPERIOR')
  AND campo.codigo = 'PRUEBA_INGLES'
ON CONFLICT (campo_id, codigo) DO UPDATE SET
    nombre = EXCLUDED.nombre,
    orden = EXCLUDED.orden,
    activa = EXCLUDED.activa;

DO $$
DECLARE
    criterios_configurados integer;
    opciones_configuradas integer;
BEGIN
    SELECT count(DISTINCT criterio.id), count(opcion.id)
    INTO criterios_configurados, opciones_configuradas
    FROM public.rubrica_hoja_vida rubrica
    JOIN public.rubrica_hoja_vida_aspecto aspecto ON aspecto.rubrica_id = rubrica.id
    JOIN public.rubrica_hoja_vida_categoria categoria ON categoria.aspecto_id = aspecto.id
    JOIN public.rubrica_hoja_vida_criterio criterio ON criterio.categoria_id = categoria.id
    JOIN public.rubrica_hoja_vida_criterio_campo campo
        ON campo.criterio_id = criterio.id AND campo.codigo = 'PRUEBA_INGLES' AND campo.activo
    JOIN public.rubrica_hoja_vida_criterio_campo_opcion opcion
        ON opcion.campo_id = campo.id AND opcion.activa
    WHERE rubrica.codigo = 'HV_INSTITUCIONAL_2026_V1'
      AND categoria.codigo = 'DOCENCIA_NIVEL_INGLES'
      AND criterio.codigo IN ('INGLES_B1', 'INGLES_B2', 'INGLES_C1_SUPERIOR');

    IF criterios_configurados <> 3 OR opciones_configuradas <> 30 THEN
        RAISE EXCEPTION
            'La configuración de pruebas de inglés quedó incompleta: % criterios y % opciones.',
            criterios_configurados, opciones_configuradas;
    END IF;
END $$;

UPDATE public.rubrica_hoja_vida_criterio criterio
SET orden = CASE criterio.codigo
        WHEN 'DIPLOMADO_DOCENCIA' THEN 4
        WHEN 'ESPECIALIZACION_DOCENCIA' THEN 5
        WHEN 'MAESTRIA_DOCENCIA' THEN 6
        ELSE criterio.orden
    END
FROM public.rubrica_hoja_vida_categoria categoria
JOIN public.rubrica_hoja_vida_aspecto aspecto ON aspecto.id = categoria.aspecto_id
JOIN public.rubrica_hoja_vida rubrica ON rubrica.id = aspecto.rubrica_id
WHERE criterio.categoria_id = categoria.id
  AND rubrica.codigo = 'HV_INSTITUCIONAL_2026_V1'
  AND categoria.codigo = 'DOCENCIA_NIVEL_INGLES';

UPDATE public.rubrica_hoja_vida_criterio criterio
SET nombre = CASE criterio.codigo
        WHEN 'DE_2_A_3' THEN '11.1. De 2 a 5 años'
        WHEN 'MAS_DE_3' THEN '11.2. Más de 5 años'
        ELSE criterio.nombre
    END
FROM public.rubrica_hoja_vida_categoria categoria
JOIN public.rubrica_hoja_vida_aspecto aspecto ON aspecto.id = categoria.aspecto_id
JOIN public.rubrica_hoja_vida rubrica ON rubrica.id = aspecto.rubrica_id
WHERE criterio.categoria_id = categoria.id
  AND rubrica.codigo = 'HV_INSTITUCIONAL_2026_V1'
  AND categoria.codigo = 'EXPERIENCIA_PROFESIONAL';

COMMIT;
