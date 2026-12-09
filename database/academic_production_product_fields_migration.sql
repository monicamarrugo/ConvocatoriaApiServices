BEGIN;

DO $$
BEGIN
    IF to_regclass('public.rubrica_hoja_vida_criterio_campo') IS NULL THEN
        RAISE EXCEPTION
            'Primero debe ejecutar database/resume_criterion_fields_migration.sql.';
    END IF;
END $$;

-- La configuración anterior reunía el nombre del producto y la revista/editorial
-- en un único campo. Se conserva inactiva para mantener sus valores históricos,
-- pero se mueve a un orden negativo reservado. La restricción de orden también
-- considera los campos inactivos y, si permaneciera en 1, impediría el INSERT.
UPDATE public.rubrica_hoja_vida_criterio_campo campo
SET activo = false,
    reemplaza_nombre_producto = false,
    orden = -campo.id::integer
FROM public.rubrica_hoja_vida_criterio criterio
JOIN public.rubrica_hoja_vida_categoria categoria
    ON categoria.id = criterio.categoria_id
JOIN public.rubrica_hoja_vida_aspecto aspecto
    ON aspecto.id = categoria.aspecto_id
JOIN public.rubrica_hoja_vida rubrica
    ON rubrica.id = aspecto.rubrica_id
WHERE campo.criterio_id = criterio.id
  AND campo.codigo = 'IDENTIFICACION_PRODUCTO'
  AND rubrica.codigo = 'HV_INSTITUCIONAL_2026_V1'
  AND aspecto.codigo = 'PRODUCCION_ACADEMICA'
  AND categoria.codigo IN ('ARTICULOS', 'LIBROS', 'CAPITULOS_LIBRO');

-- El nombre principal continúa en evaluacion_hoja_vida_detalle.nombre_producto.
-- Revista y editorial son campos configurables adicionales e independientes.
INSERT INTO public.rubrica_hoja_vida_criterio_campo
    (criterio_id, codigo, etiqueta, tipo, requerido, orden, texto_ayuda,
     reemplaza_nombre_producto, activo)
SELECT criterio.id,
       CASE categoria.codigo
           WHEN 'ARTICULOS' THEN 'NOMBRE_REVISTA'
           ELSE 'NOMBRE_EDITORIAL'
       END,
       CASE categoria.codigo
           WHEN 'ARTICULOS' THEN 'Nombre de la revista'
           ELSE 'Nombre de la editorial'
       END,
       'TEXTO',
       true,
       1,
       CASE categoria.codigo
           WHEN 'ARTICULOS' THEN
               'Ingrese el nombre completo de la revista en la que fue publicado el artículo.'
           ELSE
               'Ingrese el nombre completo de la editorial que publicó el producto.'
       END,
       false,
       true
FROM public.rubrica_hoja_vida rubrica
JOIN public.rubrica_hoja_vida_aspecto aspecto
    ON aspecto.rubrica_id = rubrica.id
JOIN public.rubrica_hoja_vida_categoria categoria
    ON categoria.aspecto_id = aspecto.id
JOIN public.rubrica_hoja_vida_criterio criterio
    ON criterio.categoria_id = categoria.id
WHERE rubrica.codigo = 'HV_INSTITUCIONAL_2026_V1'
  AND aspecto.codigo = 'PRODUCCION_ACADEMICA'
  AND categoria.codigo IN ('ARTICULOS', 'LIBROS', 'CAPITULOS_LIBRO')
ON CONFLICT (criterio_id, codigo) DO UPDATE SET
    etiqueta = EXCLUDED.etiqueta,
    tipo = EXCLUDED.tipo,
    requerido = EXCLUDED.requerido,
    orden = EXCLUDED.orden,
    texto_ayuda = EXCLUDED.texto_ayuda,
    reemplaza_nombre_producto = EXCLUDED.reemplaza_nombre_producto,
    activo = EXCLUDED.activo;

DO $$
DECLARE
    criterios_esperados integer;
    campos_configurados integer;
    campos_anteriores_activos integer;
BEGIN
    SELECT count(*)
    INTO criterios_esperados
    FROM public.rubrica_hoja_vida rubrica
    JOIN public.rubrica_hoja_vida_aspecto aspecto
        ON aspecto.rubrica_id = rubrica.id
    JOIN public.rubrica_hoja_vida_categoria categoria
        ON categoria.aspecto_id = aspecto.id
    JOIN public.rubrica_hoja_vida_criterio criterio
        ON criterio.categoria_id = categoria.id
    WHERE rubrica.codigo = 'HV_INSTITUCIONAL_2026_V1'
      AND aspecto.codigo = 'PRODUCCION_ACADEMICA'
      AND categoria.codigo IN ('ARTICULOS', 'LIBROS', 'CAPITULOS_LIBRO');

    IF criterios_esperados = 0 THEN
        RAISE EXCEPTION
            'No se encontraron los criterios de artículos, libros y capítulos de libro en la rúbrica.';
    END IF;

    SELECT count(*) FILTER (
               WHERE campo.codigo = CASE categoria.codigo
                   WHEN 'ARTICULOS' THEN 'NOMBRE_REVISTA'
                   ELSE 'NOMBRE_EDITORIAL'
               END
               AND campo.tipo = 'TEXTO'
               AND campo.requerido
               AND NOT campo.reemplaza_nombre_producto
               AND campo.activo),
           count(*) FILTER (
               WHERE campo.codigo = 'IDENTIFICACION_PRODUCTO'
               AND campo.activo)
    INTO campos_configurados, campos_anteriores_activos
    FROM public.rubrica_hoja_vida rubrica
    JOIN public.rubrica_hoja_vida_aspecto aspecto
        ON aspecto.rubrica_id = rubrica.id
    JOIN public.rubrica_hoja_vida_categoria categoria
        ON categoria.aspecto_id = aspecto.id
    JOIN public.rubrica_hoja_vida_criterio criterio
        ON criterio.categoria_id = categoria.id
    LEFT JOIN public.rubrica_hoja_vida_criterio_campo campo
        ON campo.criterio_id = criterio.id
    WHERE rubrica.codigo = 'HV_INSTITUCIONAL_2026_V1'
      AND aspecto.codigo = 'PRODUCCION_ACADEMICA'
      AND categoria.codigo IN ('ARTICULOS', 'LIBROS', 'CAPITULOS_LIBRO');

    IF campos_configurados <> criterios_esperados OR campos_anteriores_activos <> 0 THEN
        RAISE EXCEPTION
            'La configuración quedó incompleta: % de % campos separados y % campos anteriores activos.',
            campos_configurados,
            criterios_esperados,
            campos_anteriores_activos;
    END IF;
END $$;

COMMIT;

-- Script manual e idempotente. La aplicación NO lo ejecuta automáticamente.
