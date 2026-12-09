# Visibilidad de rectificaciones

Ejecutar con PUBLICATION_QA_CONNECTION apuntando a una copia desechable en localhost cuyo nombre empiece por udc_publication_qa_. Requiere datos de evaluación y rectificaciones existentes. Nunca utilizar una base real. Las modificaciones de prueba se realizan dentro de una transacción que se revierte.

Comprueba que el resumen mantiene puntaje, decisión y justificación originales antes de la publicación posterior, sin revelar los metadatos de la rectificación; después de publicar muestra la corrección. Verifica la prohibición de una segunda reclamación. Para hoja de vida verifica además detalle, fuente del PDF individual y acceso interno a la evaluación corregida. La copia utilizada contiene rectificaciones de requisitos mínimos y hoja de vida.

El control se aplica a las tres etapas con reclamaciones mediante CorrectedEvaluation.LoadAsync(publishedOnly: true). Los consumidores internos conservan el acceso a la corrección. El endpoint público del reporte utiliza explícitamente publishedOnly: true.

No requiere SQL adicional. Compilar y desplegar la API; las bases deben tener previamente las columnas de publicaciones posteriores. Los archivos y paquetes de producción no se actualizan con esta prueba.
