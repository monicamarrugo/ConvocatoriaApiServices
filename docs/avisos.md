# Avisos

Aplicar `database/avisos_migration.sql` y `database/aviso_attachment_migration.sql` antes de desplegar la API. Crean la tabla y las columnas del adjunto sin publicar contenido. Ambas migraciones están aplicadas en la base local.

El botón **Avisos**, junto a Normatividad en el inicio, abre `/avisos`. La consulta es pública y muestra sólo avisos activos, ordenados por fecha de creación descendente. Título y descripción se muestran como texto simple, conservando saltos de línea.

Comisión Central y Administrador tienen **Gestión de avisos** en `/convocatoria/avisos`: crear, editar, activar y desactivar. Un aviso nuevo se prepara inactivo por defecto; activar y guardar lo hace público. Admite un archivo opcional de hasta 10 MB, reemplazable o removible al editar. Título obligatorio de hasta 200 caracteres; descripción obligatoria de hasta 10000. Se registran fecha y usuario de creación y última modificación. El archivo se guarda junto con el aviso en PostgreSQL, de forma atómica y cubierto por el respaldo de la base.

El servidor protege todos los endpoints de gestión con rol y cambio de contraseña. `GET /api/avisos` y `GET /api/avisos/{id}/archivo` son anónimos y sólo permiten avisos activos. Los adjuntos de avisos inactivos se descargan por la ruta autenticada `gestion/{id}/archivo`. Los archivos se entregan como descarga con `application/octet-stream` y `nosniff`. La respuesta evita caché para reflejar retiros de publicación.

Pruebas HTTP con base local y `ConnectionStrings__Ef_Postgres_Db` configurada:

```powershell
dotnet build tests/Avisos.Checks/Avisos.Checks.csproj --output ../tmp/avisos-checks
dotnet ../tmp/avisos-checks/Avisos.Checks.dll
```

Verifican permisos, validación, creación, edición, activación, retiro y visibilidad pública. Los avisos de prueba se revierten al terminar. `--migrate` aplica primero la migración local si aún falta.
