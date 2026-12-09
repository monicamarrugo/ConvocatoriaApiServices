# Configuración de resultados por etapa

## 1. Base de datos

Ejecute completos, una sola vez y desde Query Tool de pgAdmin, estos archivos en el orden indicado:

1. `database/stage_results_migration.sql`
2. `database/publication_claims_migration.sql`
3. `database/minimum_requirements_not_applicable_migration.sql`
4. `database/minimum_requirements_order_migration.sql`
5. `database/academic_competencies_restructure_migration.sql`

La API no aplica estas migraciones automáticamente. El tercer script agrega el estado `No aplica`, habilita inicialmente el certificado de competencia en lengua inglesa mediante su nombre y deja una consulta para verificar el registro actualizado. El cuarto agrega el orden único de presentación de los requisitos; su valor inicial se asigna por código y posteriormente puede ajustarse desde la base de datos. El quinto crea la rúbrica versionada de competencias académicas, los detalles por evaluador, sus actas individuales y la consolidación vigente por aspirante.

Antes de ejecutarlo se recomienda generar una copia de seguridad de la base de datos.

## 2. Archivos físicos

El borrador del acta de requisitos mínimos se genera dinámicamente en PDF con los datos guardados y no necesita una plantilla física. `ResultActsDirectory` es el directorio raíz donde la API guarda únicamente las actas individuales firmadas que carga la comisión.

Ejemplo para desarrollo en `appsettings.Development.json` o secretos de usuario:

```json
{
  "StageDocuments": {
    "ResultActsDirectory": "C:\\ConvocatoriaData\\Actas",
    "PublishedResultsDirectory": "C:\\ConvocatoriaData\\ResultadosPublicados",
    "ClaimResponsesDirectory": "C:\\ConvocatoriaData\\RespuestasReclamaciones",
    "InstitutionalLogoPath": "Assets\\udc-logo.png",
    "MaxActSizeBytes": 10485760,
    "MaxPublicDocumentSizeBytes": 20971520
  },
  "PublicResults": {
    "SessionMinutes": 30
  }
}
```

La carpeta de actas se crea automáticamente cuando se guarda la primera acta, siempre que la cuenta que ejecuta la API tenga permisos.

## 3. Configuración para IIS

En el `web.config` publicado pueden definirse estas variables dentro de `aspNetCore/environmentVariables`:

```xml
<environmentVariables>
  <environmentVariable name="StageDocuments__ResultActsDirectory" value="D:\ConvocatoriaData\Actas" />
  <environmentVariable name="StageDocuments__PublishedResultsDirectory" value="D:\ConvocatoriaData\ResultadosPublicados" />
  <environmentVariable name="StageDocuments__ClaimResponsesDirectory" value="D:\ConvocatoriaData\RespuestasReclamaciones" />
  <environmentVariable name="StageDocuments__InstitutionalLogoPath" value="Assets\udc-logo.png" />
  <environmentVariable name="StageDocuments__MaxActSizeBytes" value="10485760" />
  <environmentVariable name="StageDocuments__MaxPublicDocumentSizeBytes" value="20971520" />
  <environmentVariable name="PublicResults__SessionMinutes" value="30" />
</environmentVariables>
```

La identidad del Application Pool necesita permisos de lectura, escritura y modificación sobre las tres carpetas configuradas.

No guarde las actas dentro de la carpeta publicada de la API, porque una nueva publicación podría eliminarlas.

## 4. Fechas de escritura

Las consultas y descargas funcionan fuera del rango. El frontend deshabilita edición, selección de acta y guardado, y el backend vuelve a validar el rango para impedir que se omita la restricción desde una llamada directa.

Las fechas son inclusivas. Se ajustan manualmente por convocatoria y etapa en `convocatoria_etapa`.

## 5. Flujo del acta de requisitos mínimos

1. La comisión diligencia y guarda el detalle, el resultado automático y la observación general.
2. El sistema genera el formato institucional en PDF con facultad, programa, aspirante, identificación, código del perfil, requisitos, estados, observaciones y seis espacios para firma manual. La observación general continúa guardada en el sistema, pero no aparece en el acta institucional.
3. La comisión imprime o firma externamente el documento.
4. La comisión carga el acta firmada en PDF y vuelve a guardar la evaluación.

## 6. Publicación y reclamaciones

- `COMITE_CENTRAL` y `ADMINISTRADOR` pueden publicar o retirar una etapa completa.
- Para publicar es obligatorio cargar primero un PDF consolidado oficial.
- El PDF activo queda disponible públicamente sin código de inscripción.
- Los resultados individuales sólo son visibles cuando `convocatoria_etapa.resultados_publicados` es verdadero.
- Una reclamación exige etapa publicada, tipo que permita reclamar, bandera habilitada y fecha/hora dentro del rango.
- La consulta individual usa únicamente el código de inscripción y genera una sesión temporal limitada a esa inscripción.
- La respuesta oficial a una reclamación es un PDF único e inmodificable después de publicarlo.
