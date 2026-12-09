# Prueba de recuperación manual de correo

Consultar `../../database/20261117_reenvio_manual_correos.md`. Compilar en salida aislada y ejecutar desde la raíz D:/Jobs/UDC. MAIL_QA_CONNECTION debe apuntar a una copia desechable de PostgreSQL en localhost con prefijo udc_mail_recovery_qa_, con migración nueva aplicada, un usuario y una inscripción con documentos. Se modifica esa copia. Nunca se envían correos reales: el transporte es un fake.
