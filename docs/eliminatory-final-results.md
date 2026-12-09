# Pruebas eliminatorias y resultado final

Para ser elegible, el aspirante debe obtener al menos 70 puntos en estudio y valoración de hoja de vida y al menos 70 en competencias académicas. El puntaje ponderado conserva los pesos 60 % y 40 %; una nota alta no compensa una prueba inferior a 70. Exactamente 70 cumple el mínimo.

La consulta individual muestra «No continúa en el concurso.» al final del resumen de cualquiera de estas dos etapas con puntaje vigente inferior a 70, antes de la sección de reclamaciones. Se respetan la publicación y las rectificaciones. No se agrega el mensaje a etapas pendientes, a otras etapas ni a puntajes de 70 o superiores.

Las publicaciones finales existentes conservan sus datos y PDF publicados. Cuando la nueva regla cambia su decisión, el control de vigencia detecta la diferencia con el cálculo actual; corresponde regenerar y publicar el documento actualizado mediante el flujo habitual.

Verificación: `tests/FinalResults.Checks` cubre el límite de 70 y notas compensatorias; `tests/PublicResults.Checks` cubre el mensaje, rectificaciones y restricción a resultados publicados con una transacción local que se revierte al terminar.
