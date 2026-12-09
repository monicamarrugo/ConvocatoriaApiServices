# Acta consolidada de prueba psicológica

La etapa 2 permite generar, cargar y descargar el acta consolidada para Comisión Central y Administrador. Conserva el flujo de versiones, firma y detección de cambios de las demás etapas. Las comisiones de unidad mantienen sólo consulta de resultados e informes de sus perfiles asignados.

El formato incluye número consecutivo, perfil, código de registro, documento de identidad, facultad, programa y resultado (APROBADO / NO APROBADO), además de las firmas de María Elisa Rodríguez Luna y Dayana Solano Bru. Los resultados registrados se incluyen aunque no tengan un informe individual adjunto; los pendientes se informan mediante el contador existente.

No requiere migración. Pruebas: `PsychologicalConsolidated.Checks` genera muestras de 1, 14 y 29 aspirantes y verifica etiquetas; `CommissionResults.Checks` verifica aislamiento de perfiles y restricciones de gestión.
