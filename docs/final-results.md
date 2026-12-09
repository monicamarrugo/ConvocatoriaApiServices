# Resultados finales en actas consolidadas

Aplicar `database/final_results_consolidated_migration.sql` después de las migraciones de etapas y actas consolidadas. Es idempotente; también debe ejecutarse al configurar nuevas convocatorias. Crea la etapa `RESULTADOS_FINALES` con orden 5 para convocatorias con competencias académicas configuradas. No publica resultados ni habilita reclamaciones.

La pantalla calcula hoja de vida × 60 % + competencias × 40 %, con aportes redondeados a cuatro decimales, y clasifica desde 70 como Elegible. Usa resultados rectificados cuando existen y exige un consolidado de competencias vigente. Los puntajes ausentes permanecen nulos, con resultado Pendiente. No se incluyen como pendientes quienes ya fueron rechazados en hoja de vida y no tienen un resultado vigente de competencias.

Para publicar el PDF, Comisión Central o Administrador usa **Resultados y reclamaciones → 5. Resultados finales**, carga el documento y autoriza su publicación. El PDF aparece en el listado público de resultados publicados; puede reemplazarse o retirarse con los controles existentes. Generar o cargar el acta firmada en Actas consolidadas no publica automáticamente el documento. Esta etapa no habilita reclamaciones.

El acta y el panel de Comisión Central muestran los puntajes originales de hoja de vida y competencias sobre 100; únicamente la columna de puntaje final aplica 60 % y 40 %. La versión de formato es 2: se debe regenerar el acta anterior antes de cargar su firma.

Aplicar también `database/public_final_results_snapshot_migration.sql` antes de desplegar. Al cargar un PDF de resultados finales se conservan, en esa versión del documento, los puntajes actuales calculados por el mismo servicio de Actas consolidadas. El responsable debe cargar el acta actualizada correspondiente a esos valores. La consulta autenticada del aspirante muestra sólo su fila de esa versión, únicamente cuando está publicada, con puntajes originales, pesos, aportes y total. Cambios posteriores en evaluaciones no modifican esta copia; el panel de publicación indica que debe reemplazarse el PDF. Retirar la publicación oculta también el detalle. Los PDF anteriores a la migración no se alteran ni se rellenan con valores actuales: deben reemplazarse para habilitar el detalle individual.

En la consulta del aspirante, requisitos mínimos incluye verificación y observación por documento; competencias incluye únicamente promedios y aportes por competencia esencial/secundaria de un consolidado vigente y completo. No se exponen nombres, identificaciones, notas ni evaluaciones individuales de los evaluadores. Las rectificaciones se presentan como resultado vigente, distinguiendo el desglose original cuando difiere.

El PDF incluye únicamente filas completas. Los pendientes se muestran en el panel y se contabilizan en la versión generada. El filtro por perfil afecta a la consulta; el acta institucional incluye todos los perfiles, como en las otras etapas.

Las versiones, archivos firmados y detalles se guardan en las tablas existentes de actas consolidadas. Cada detalle referencia el resultado de hoja de vida y conserva el puntaje final; el desglose queda en el PDF generado. La huella de origen incluye los dos puntajes, aportes, decisiones fuente, candidatos pendientes y datos de identificación. Cambios incluso con igual suma final exigen regenerar antes de cargar el acta firmada.

Pruebas de cálculo, límites, pendientes e invalidación:

```powershell
dotnet run --project tests/FinalResults.Checks/FinalResults.Checks.csproj
```

Pruebas de consulta con PostgreSQL local (requieren `ConnectionStrings__Ef_Postgres_Db` y etapas/rúbricas configuradas; los datos de prueba se revierten):

```powershell
dotnet run --project tests/PublicResults.Checks/PublicResults.Checks.csproj
```
