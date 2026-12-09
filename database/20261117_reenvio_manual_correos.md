# Recuperación manual de notificaciones

## Alcance

Nueva opción **Notificaciones de correo**, exclusiva del administrador, en `/convocatoria/notificaciones-correo`. Consulta los registros FALLIDO de correo_envio, permite filtrar por código/destinatario y tipo y muestra el historial de recuperación. Cada página contiene hasta 25 registros. El fallo original permanece como evidencia; el estado de recuperación se muestra aparte.

El administrador revisa la versión de texto y el destinatario y pulsa Confirmar reenvío. Se usa la plantilla actual y la cuenta SMTP configurada. El cuerpo reconstruido queda registrado en el intento manual. No se ejecuta SaveInscripcion, FinalizeRegistration ni ninguna operación de documentos, resultados o reclamaciones.

Primera versión limitada a fallos históricos 5.4.5 / Daily user sending limit exceeded y tipos REGISTRO_INSCRIPCION y FINALIZACION_INSCRIPCION. CIERRE_SESION_DOCUMENTOS y otros errores se muestran para revisión, sin reenvío. La base no guarda el contenido histórico del correo, por lo que no se inventan listas de documentos de sesiones anteriores. Para finalización se exige inscripción finalizada y documentos existentes; se leen sus categorías y tipologías actuales. Si cambió el destinatario, no se envía.

## Protección frente a duplicados

Se revisa si existe un ENVIADO equivalente por inscripción, tipo y destinatario (sin distinguir mayúsculas). Se reserva el intento en una transacción con bloqueo PostgreSQL por evento, de modo que IDs fallidos duplicados o dos procesos IIS no permitan el mismo reenvío manual simultáneo. La reserva se confirma antes de SMTP.

EN_PROCESO, ENVIADO y REVISION bloquean nuevos reenvíos equivalentes. No hay recuperación automática de reservas antiguas: si la API se detiene o el resultado es incierto, debe revisarse la aceptación en SMTP antes de una intervención manual. Esto reduce duplicados, pero SMTP no ofrece una garantía absoluta de entrega exactamente una vez. ENVIADO significa aceptado por el servidor, no recibido en bandeja de entrada.

Un rechazo SMTP explícito deja FALLIDO; un error ambiguo o timeout deja REVISION. El límite del intento SMTP es 45 segundos. No se lanzan nuevos intentos por cierre de la página ni en segundo plano. Ante otro error de cuota, detener la recuperación manual y revisar la disponibilidad de la cuenta; no insistir repetidamente.

## Cambios y puesta en marcha

- Nueva tabla `correo_reintento_manual`, con referencia al fallo original, administrador, fechas, estado, contenido y auditoría del nuevo envío cuando está disponible.
- Se reutiliza `SmtpEmailSender` sin modificar su implementación ni el envío automático actual.
- Aplicar `20261117_reenvio_manual_correos.sql` antes de desplegar la API y frontend. Es aditivo e idempotente. No hay migración automática.
- El SQL ya fue aplicado a la base LOCAL con respaldo `tmp/mail-recovery/local-before-*.backup`. No se modificó producción, no se enviaron correos reales de prueba y no se prepararon ZIP nuevos.
- Para producción seguir `D:/Jobs/UDC/deployment/PROCEDIMIENTO_PUBLICACION.md`; respaldar, conservar appsettings.Production.json y uploads. La cuenta SMTP sigue siendo la configurada en el servidor. Revertir binarios no requiere eliminar la tabla nueva.
- Reiniciar la API local y entrar como administrador para probar la pantalla. No pulsar Confirmar reenvío sobre destinatarios reales salvo que se desee enviarles la notificación.

## Postman

Todas las rutas requieren Bearer token de ADMINISTRADOR y contraseña ya cambiada según la política actual. En producción la base es `https://concursodocenteplanta.unicartagena.edu.co/backend`.

1. `GET /api/notificaciones-correo?page=1&search=CODIGO&type=REGISTRO_INSCRIPCION`.
2. `GET /api/notificaciones-correo/ID/vista-previa`. Revisar destinatario, contenido y canRetry.
3. `POST /api/notificaciones-correo/ID/reintentar`, Content-Type application/json, cuerpo `{"confirmar":true}`. Este paso sí envía correo.
4. `GET /api/notificaciones-correo/ID/historial`.

200 indica reenvío aceptado por SMTP; 409 indica bloqueo o fallo con mensaje y estado. No repetir automáticamente un POST si hubo timeout o desconexión: consultar primero el historial.

## Verificación

`tests/MailRecoveryChecks` usa un remitente simulado y una copia de PostgreSQL en localhost con prefijo obligatorio `udc_mail_recovery_qa_`. La variable MAIL_QA_CONNECTION contiene la conexión y no se imprime. La prueba modifica únicamente esa copia; no usar una base real. Cubre filtrado, plantilla/código, destinatario modificado, inscripción sin finalizar, SMTP deshabilitado, límite diario, éxito anterior, rechazo, reintento exitoso, bloqueo de duplicados entre IDs distintos, concurrencia entre conexiones, resultado incierto y autorización exclusiva de administrador. Compara huellas de las tablas de negocio antes/después del reenvío. API y Angular producción compilan correctamente.
