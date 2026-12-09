# Informes psicológicos individuales

La pantalla de prueba psicológica permite cargar, reemplazar y descargar un PDF por inscripción. La carga es independiente del registro del resultado y no modifica la decisión del aspirante.

- Carga: roles Psicología y Administrador, según los permisos existentes de la pantalla.
- Consulta adicional: la etapa 2 de Actas/Resultados consolidados incluye la columna Informe psicológico para Comisión Central, Administrador y comisiones de unidad. Las comisiones de unidad sólo reciben metadatos y descargan informes de inscripciones en sus perfiles asignados. El endpoint de descarga verifica el alcance del usuario en cada solicitud.
- Carga: etapa psicológica activa y dentro de sus fechas; aspirante aprobado en requisitos mínimos, considerando rectificaciones.
- Archivo: PDF de hasta 10 MB (o el límite menor configurado en `StageDocuments.MaxActSizeBytes`).
- Descarga: disponible para los roles autorizados incluso después del cierre de la etapa; no se publica en la consulta pública de resultados.
- Al reemplazar, se guarda el nuevo documento y se elimina el archivo anterior después de confirmar los metadatos.

## Instalación

Ejecutar `database/psychological_individual_report_migration.sql` antes de iniciar la versión actualizada de la API. La migración es idempotente y ya fue aplicada en la base local durante la verificación.

Los archivos se almacenan bajo el directorio existente `StageDocuments.ResultActsDirectory`, en una subcarpeta `INFORMES_PSICOLOGICOS` de cada convocatoria. Debe conservarse este almacenamiento junto con la base de datos en los respaldos. Los documentos se sirven mediante endpoints autenticados; no se incluyen en las publicaciones de resultados.

## Verificación

`tests/PsychologicalReports.Checks` verifica mediante HTTP los permisos, carga, descarga, reemplazo, aislamiento entre aspirantes, validación de archivos, cierre de etapa y conservación de decisiones. Requiere una conexión PostgreSQL local y revierte los datos de prueba; `--migrate` aplica primero la migración fuera de la transacción de pruebas.
