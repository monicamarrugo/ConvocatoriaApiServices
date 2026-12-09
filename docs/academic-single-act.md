# Acta única de competencias académicas

Cada evaluador registra su evaluación completa. La interfaz y la API ya no ofrecen generación ni carga de actas por evaluador. No se requiere migración de base de datos; los registros históricos permanecen almacenados y conservan la invalidación existente cuando cambia su evaluación.

La opción existente de consolidación exige al menos dos evaluaciones completas y calcula el promedio de todas las evaluaciones registradas del aspirante. Si alguna no cubre la rúbrica vigente, debe corregirse antes de consolidar. No exige actas firmadas individuales.

El acta consolidada por aspirante conserva su generación, carga firmada y descarga en la pantalla de consolidación. Agregar o modificar una evaluación sigue invalidando el resultado y el acta consolidados para exigir una nueva consolidación.

Verificación: `tests/AcademicConsolidation.Checks` utiliza una base PostgreSQL local y una transacción que se revierte al terminar. Comprueba el mínimo de dos, promedios con dos y tres evaluadores sin actas, rechazo de rúbricas incompletas y etapas cerradas, y retiro de los endpoints individuales.
