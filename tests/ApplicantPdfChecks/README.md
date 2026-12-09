# Validación de archivos del aspirante

El validador común se aplica antes de escribir archivos en Documento/subir, su ruta heredada subir2 y los adjuntos de reclamaciones. Se conserva el límite de 5 MB de inscripción y el límite configurado para reclamaciones. La lectura del stream verifica el tamaño real sin confiar exclusivamente en el declarado ni en Content-Type.

Se requiere extensión PDF, cabecera y cierre válidos, estructura interpretable por PDFsharp y al menos una página. Se rechazan cifrado, scripts, adjuntos incrustados, XFA, multimedia y acciones externas. El recorrido considera referencias, arrays y diccionarios, evita ciclos y limita objetos visitados. No reescribe el PDF ni altera firmas digitales. No constituye análisis antivirus ni certifica todo el contenido visual de cada página.

En inscripción se conserva el nombre original saneado, y CreateNew evita sobrescribir archivos existentes. Si el nombre ya existe se solicita otro nombre. Los adjuntos de reclamaciones mantienen el identificador interno y su nombre original para descargar. Los documentos cargados anteriormente no son revalidados automáticamente.

Ejecutar desde D:/Jobs/UDC con fixtures bajo tmp/upload-security/fixtures. El generador de fixtures está en tmp/upload-security/fixtures.py (pypdf). Pruebas: PDF válido, archivo renombrado, cabecera falsa, truncado, contenido añadido después de EOF, cifrado, JavaScript, adjuntos, URI, extensión y tamaños falsos/excesivos.

No requiere cambios de base de datos ni paquetes nuevos. Compilación API correcta. Pendiente despliegue manual; no se modificó producción.
