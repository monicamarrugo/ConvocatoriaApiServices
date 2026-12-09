# Reclamaciones: evaluación corregida y actas definitivas

Implementado para requisitos mínimos, estudio y valoración de hoja de vida y competencias académicas.

## Uso

1. Registrar la respuesta y su decisión mediante el flujo existente.
2. Comisión Central autoriza la rectificación cuando la reclamación prospera.
3. La comisión de unidad abre **Corregir evaluación** desde la reclamación. Requisitos mínimos y hoja de vida reutilizan sus formularios originales. Competencias presenta un único formulario con los promedios por competencia, sin modificar evaluaciones individuales.
4. Ajustar los criterios/puntajes, justificar y confirmar. El servidor recalcula el resultado y consume la autorización una sola vez. Se conservan los datos originales y una copia completa de la evaluación antes y después en la rectificación.
5. En **Actas consolidadas**, cada una de estas tres etapas incluye **Resultados definitivos después de reclamaciones**. Requisitos mínimos lista admitidos y no admitidos; las otras dos etapas listan aprobados, conforme a los títulos del documento suministrado.
6. La marca y el filtro **Ingresó por reclamación** se aplican en pantalla sólo al cambio de No admitido/No aprobado a Admitido/Aprobado. Desde el ajuste del 13 de noviembre, el PDF no incluye asteriscos ni nota de ingreso por reclamación. Los filtros no limitan el PDF institucional.
7. Para generar/cargar el acta definitiva deben estar publicados los resultados, haber terminado el plazo de reclamaciones, estar respondidas todas con decisión, haberse aplicado las que prosperaron y no quedar evaluaciones pendientes. Sólo Administrador/Comisión Central pueden generar y cargar estas actas. Las comisiones de unidad consultan únicamente sus perfiles.

Las versiones ordinarias y definitivas y sus documentos firmados se guardan por separado. Se conserva la numeración global existente de versiones por etapa. Un cambio en los resultados invalida la versión generada para nueva carga de firma.

## Publicación

Antes de publicar esta API, respaldar y ejecutar `20261110_reclamaciones_detalle_definitivas.sql` con `ON_ERROR_STOP=1`. Es aditivo e idempotente: agrega dos columnas de historial JSON y la clasificación de acta definitiva. No cambia datos de evaluaciones anteriores ni obliga a rehacer rectificaciones históricas.

Se requiere publicar frontend y API juntos. Seguir `deployment/PROCEDIMIENTO_PUBLICACION.md`; conservar appsettings.Production.json y documentos del servidor. No ejecutar migraciones automáticas.

El script ya se aplicó a la base local después de generar `D:\Jobs\UDC\backups\reclamaciones_pre_20261110110823.backup`. Reiniciar la API local para cargar el código nuevo. No se aplicó en producción ni se modificó el paquete `20261110-104105`, preparado antes de estos cambios.

## Verificación

Compilación API Release y frontend production; comprobación de plantillas Angular después de integrar confirmaciones. Pruebas de servicio contra una copia aislada de la base local: alcance de comisión, autorización, payload inválido, cálculo automático, límite 69/70, no reutilización de autorización, conservación de originales y evaluaciones individuales, detalle público corregido, marca de ingreso, bloqueo por plazo, generación/carga/descarga de firmas, separación de versiones y detección de cambios. Revisión visual de los tres PDF definitivos con varias páginas.

No se realizó una sesión de navegación manual completa con cuentas reales. Los formatos de referencia tenían títulos recortados y una cuarta página sólo con el logo; los nuevos PDF muestran los títulos completos y no agregan esa página vacía.
