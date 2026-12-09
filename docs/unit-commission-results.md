# Consulta de resultados por Comisión de Unidad

El rol `EVALUADOR` puede abrir **Actas consolidadas** y consultar las cinco etapas con las mismas tablas y filtro por perfil de Comisión Central. La consulta interna no depende de la publicación para aspirantes.

El servidor obtiene la comisión del usuario autenticado y limita inscripciones, resultados, resultados finales y contadores a los perfiles asignados en `facultadperfil`. Sin una comisión autorizada, devuelve tablas vacías y contadores en cero. Las descargas individuales comprueban la pertenencia de la inscripción, incluidos los identificadores negativos de actas de evaluadores.

La Comisión de Unidad no recibe información de versiones consolidadas ni controles de generación, carga o descarga institucional. Los tres endpoints de actas consolidadas exigen `ADMINISTRADOR` o `COMITE_CENTRAL`; el servicio también verifica ese alcance. Comisión Central y Administrador conservan la vista completa.

No requiere migración de base de datos. Reiniciar la API y actualizar el frontend para aplicar el cambio.

## Verificación

Con `ConnectionStrings__Ef_Postgres_Db` apuntando a PostgreSQL local:

```powershell
dotnet run --project tests/CommissionResults.Checks/CommissionResults.Checks.csproj
```

Las pruebas preparan dos comisiones en una transacción y verifican las cinco etapas, filas, contadores, acceso sin comisión, descargas individuales permitidas/denegadas y restricciones de los endpoints institucionales. Todos los cambios de datos se revierten al finalizar.
