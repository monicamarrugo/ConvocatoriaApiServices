# Verificación de publicaciones por tipo

Esta prueba modifica datos: usar exclusivamente una copia local desechable cuyo nombre comience por `udc_publication_qa_`, con evaluaciones y reclamaciones de prueba. Nunca apuntar a una base de uso real. Aplicar previamente ambos scripts de noviembre de 2026 indicados en la documentación de publicaciones.

Establecer `PUBLICATION_QA_CONNECTION` mediante una variable de entorno sin guardar ni imprimir credenciales. Compilar este proyecto en una carpeta aislada y ejecutar el DLL desde la raíz del workspace. La prueba rechaza servidores distintos de localhost y nombres de base fuera del prefijo indicado. Genera archivos de prueba bajo `tmp/publication-types/tests`.

Comprueba independencia de las publicaciones, privacidad del borrador, revocación de descargas reemplazadas, restricciones de cierre y permisos, y visibilidad del resultado individual. Requiere restaurar la copia antes de una nueva ejecución si se desea repetir con los mismos datos iniciales.
