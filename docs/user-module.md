# Módulo de usuarios

## Configuración requerida

La cadena de conexión y la clave JWT no deben guardarse en el repositorio:

```powershell
$env:ConnectionStrings__Ef_Postgres_Db="Host=localhost;Port=5432;Database=udc_convocatoria;Username=postgres;Password=CAMBIAR"
$env:Jwt__SigningKey="CLAVE_ALEATORIA_DE_AL_MENOS_32_BYTES"
```
$env:ConnectionStrings__Ef_Postgres_Db="Host=localhost;Port=5432;Database=udc_convocatoria;Username=postgres;Password=abc123$"

$env:Jwt__SigningKey="secretKeyConv2026$#unicartagenacom"
## Base de datos

El script idempotente está en `database/security_migration.sql`. Crea las tablas
`usuario`, `rol`, `usuario_rol` y `refresh_token`. El rol adicional `PSICOLOGIA`
se incorpora manualmente mediante `database/psychology_role_migration.sql`.
No modifica las tablas legadas.

Aplicación controlada mediante EF Core:

```powershell
dotnet ef database update --project src/Convocatoria.Infrastructure/Convocatoria.Infrastructure.csproj --startup-project src/Convocatoria.Infrastructure/Convocatoria.Infrastructure.csproj --context SecurityDbContext
```

## Primer administrador

Después de aplicar la migración y solo durante el primer arranque:

```powershell
$env:BootstrapAdmin__Enabled="true"
$env:BootstrapAdmin__UserName="admin"
$env:BootstrapAdmin__Email="mcorpasc@unicartagena.edu.co"
$env:BootstrapAdmin__Password="primerConvocatoria2026$"
```

El bootstrap solo funciona cuando no existe ningún usuario. Después del primer arranque,
establezca `BootstrapAdmin__Enabled=false` y elimine la contraseña del entorno. El primer
administrador deberá cambiar su contraseña antes de acceder a endpoints administrativos.

## Endpoints

- `POST /api/auth/login`: inicia sesión.
- `POST /api/auth/refresh`: rota el refresh token y emite un par nuevo.
- `POST /api/auth/revoke`: revoca el refresh token presentado.
- `POST /api/auth/change-password`: cambia la contraseña del usuario autenticado y revoca todas sus sesiones.
- `GET /api/users`: lista usuarios; requiere `ADMINISTRADOR`.
- `POST /api/users`: crea usuarios y asigna roles; requiere `ADMINISTRADOR`.
- `PATCH /api/users/{id}/status`: activa o desactiva un usuario; requiere `ADMINISTRADOR`.

En Swagger, use **Authorize** e ingrese únicamente el access token, sin escribir el prefijo `Bearer`.
