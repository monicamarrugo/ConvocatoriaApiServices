# Publicaciones preliminares y después de reclamaciones

Las etapas que permiten reclamaciones tienen dos PDF independientes, con archivo, fecha y visibilidad propios. Los documentos existentes se conservan como preliminares. Las demás etapas mantienen una sola publicación.

El cargue y la publicación posteriores exigen el mismo cierre que la generación de actas definitivas. Retirar una publicación no retira la otra. La consulta individual muestra el resultado vigente cuando cualquiera está publicada. Si hay rectificaciones posteriores al archivo, se solicita actualizarlo antes de volver a publicarlo.

Los títulos de las actas consolidadas de requisitos mínimos, hoja de vida y competencias académicas distinguen LISTADO PRELIMINAR y LISTADO DESPUÉS DE RECLAMACIONES. Los PDF previamente generados deben regenerarse para incorporar los títulos.

## Base de datos y despliegue

Aplicar primero `20261110_reclamaciones_detalle_definitivas.sql` y luego `20261113_publicaciones_preliminares_posteriores.sql`, con respaldo previo. El segundo script es aditivo e idempotente. Se aplicó y verificó dos veces en local; respaldo: `D:/Jobs/UDC/tmp/publication-types/local-before-final.backup`.

Se requiere desplegar API y frontend juntos. No se ha publicado en producción ni actualizado el paquete anterior. Seguir `D:/Jobs/UDC/deployment/PROCEDIMIENTO_PUBLICACION.md`; conservar la configuración y uploads del servidor.

## Validación

Compilación API y Angular producción correctas. Prueba de integración `tests/PublicationTypesChecks`: cierre, borrador privado, dos publicaciones, retiro y reemplazo independientes, descarga por ID, consulta individual, permisos y etapas sin reclamaciones. Se ejecutó sobre una copia aislada de datos con evaluaciones. Se generaron seis PDF de muestra y se comprobaron sus títulos; revisión visual de cabeceras largas.
