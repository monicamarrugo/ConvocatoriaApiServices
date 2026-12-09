# Pruebas de reclamaciones

Ejecutable de integración para una **copia desechable** de PostgreSQL. Modifica reclamaciones, resultados y publicaciones exclusivamente para preparar casos de prueba. Nunca usar una base real.

1. Clonar una base local de desarrollo con evaluaciones existentes de las tres etapas a una base cuyo nombre empiece por `udc_claims_qa_`.
2. Aplicar `database/20261110_reclamaciones_detalle_definitivas.sql` en la copia.
3. Definir `CLAIMS_QA_CONNECTION` con la conexión a esa copia. No guardar la conexión en el código ni en Git.
4. Desde `D:\Jobs\UDC`, ejecutar `dotnet run --project ConvocatoriaApiServices/tests/ClaimsWorkflowChecks/ClaimsWorkflowChecks.csproj`.

Necesita Windows para generar PDF con el logo y fuentes institucionales. Escribe documentos de prueba en `tmp/claims-change/tests`. Usar una copia nueva para ejecuciones repetidas: los datos de preparación se conservan en la copia. El ejecutable rechaza nombres de base que no tengan el prefijo de QA.
