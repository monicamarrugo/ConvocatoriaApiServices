# Eliminar un aspirante de prueba

## Alcance

`eliminar_aspirante_prueba.sql` es SQL normal para pgAdmin. Selecciona por identificación exacta y elimina TODAS las inscripciones de esa persona, incluso en otras convocatorias: documentos, requisitos, evaluaciones y sus detalles, resultados, actas individuales, informes psicológicos, reclamaciones, respuestas, autorizaciones, rectificaciones, snapshots de evaluación y trazabilidad de correos. Finalmente elimina el participante. Conserva perfiles, comisiones, rúbricas, convocatorias, usuarios y configuración. Si existe un usuario vinculado a la persona, se detiene para revisión; no borra cuentas administrativas.

## Uso

1. Respalde la base y los archivos uploads.
2. Abra el SQL en la base correcta. Reemplace REEMPLAZAR_IDENTIFICACION por la identificación exacta, manteniendo las comillas. Deje ejecutar=false.
3. Ejecute el archivo completo. Revise la persona, TODAS sus inscripciones, los conteos y el manifiesto de archivos. Exporte el resultado de columnas raiz,ruta,compartido como CSV UTF-8 con cabeceras y comas. No exporte nombres ni los otros resultados al mismo CSV.
4. Detenga la API y cualquier proceso que escriba en la base. Para el borrado definitivo, cambie ejecutar a true. Si hay actas/publicaciones compartidas, lea la sección siguiente antes de habilitar retirar_documentos_compartidos. Ejecute el archivo completo, no fragmentos. Todo el borrado de BD está dentro de una transacción; ante error ejecute ROLLBACK antes de reintentar.
5. Una vez confirmado el COMMIT, limpie los archivos del manifiesto con el complemento PowerShell. Primero use su modo de vista previa; después agregue -Eliminar. No elimine archivos si la transacción falló.
6. Revise los directorios históricos de ese código de registro y los registros de aplicación. Reinicie la API y regenere los documentos colectivos retirados antes de publicarlos nuevamente.

## Documentos compartidos

Un PDF consolidado no permite borrar solo una persona desde SQL. Se retiran las actas que la incluyen según sus detalles. Los PDF publicados externamente no contienen un índice fiable de participantes: por precaución se retiran TODAS las versiones de publicaciones de las convocatorias donde está inscrita la persona (incluidos preliminares, definitivos y finales). Esto retira temporalmente la publicación para los demás aspirantes. Sus evaluaciones individuales no se borran. La opción retirar_documentos_compartidos=false bloquea esa operación; habilitarla exige regenerar y volver a cargar los PDF correctos.

No use esa opción indiscriminadamente en una convocatoria real. Si quiere conservar publicaciones existentes, debe revisar y reemplazar esos documentos manualmente antes de proceder.

## Limpieza de archivos

Prepare un JSON con las rutas ABSOLUTAS reales del servidor; lea los valores efectivos de la configuración sin modificar appsettings.Production.json. Sustituya los ejemplos:

```json
{
  "CustomProperties:DirUploads": "C:\\RUTA_REAL\\uploads",
  "StageDocuments:ResultActsDirectory": "C:\\RUTA_REAL\\actas",
  "StageDocuments:ClaimResponsesDirectory": "C:\\RUTA_REAL\\reclamaciones",
  "StageDocuments:ConsolidatedActsDirectory": "C:\\RUTA_REAL\\consolidadas",
  "StageDocuments:PublishedResultsDirectory": "C:\\RUTA_REAL\\publicados"
}
```

```powershell
.\eliminar_archivos_aspirante_prueba.ps1 -ManifestCsv .\archivos.csv -RootsJson .\rutas.json
# Después de revisar y de confirmar el COMMIT de la BD:
.\eliminar_archivos_aspirante_prueba.ps1 -ManifestCsv .\archivos.csv -RootsJson .\rutas.json -Eliminar
```

Si el manifiesto incluye archivos compartidos autorizados para retiro, añada -IncluirCompartidos en ambos comandos. El complemento valida todas las rutas antes de borrar, rechaza salidas de las raíces y enlaces, y no borra carpetas recursivamente. Para archivos heredados con rutas absolutas se detiene y exige revisión manual.

## Límites que requieren revisión

No es posible prometer que no exista ninguna copia: el SQL y el manifiesto no borran correos ya entregados, descargas de terceros, respaldos, logs, archivos huérfanos de cargas antiguas ni PDF guardados fuera de las rutas registradas. Los historiales de archivos reemplazados pueden no tener ya referencia en BD. Revise esos archivos por separado; no vacíe uploads ni carpetas de una convocatoria completa.

La auditoría global de publicación se conserva: el código actual guarda allí configuración de etapas, fechas y usuario administrador, no datos individuales del aspirante. Los registros de correo asociados a sus códigos sí se eliminan.

## Verificación realizada

El borrado SQL se probó en la copia aislada local udc_publication_qa_, con eliminación habilitada y ROLLBACK al terminar; no se borró ningún aspirante en la base real ni archivo físico. No se requiere publicar la aplicación para ejecutar estos scripts.
