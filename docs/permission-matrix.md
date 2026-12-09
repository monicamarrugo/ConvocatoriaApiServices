# Matriz de permisos y alcance por comisión

## Reglas generales

| Funcionalidad | ADMINISTRADOR | COMITE_CENTRAL | EVALUADOR | ASPIRANTE |
|---|---|---|---|---|
| Gestión de usuarios | Sí | No | No | No |
| Consultar comisiones y perfiles | Todas | Todas | Solo su comisión | No |
| Consultar inscripciones | Todas | Todas | Solo perfiles de su comisión | No |
| Descargar documentos internos | Todas | Todas | Solo inscripciones de su comisión | No |
| Verificar requisitos mínimos | Todas | Todas | Solo inscripciones de su comisión | No |
| Evaluar hoja de vida | Todas | Todas | Solo inscripciones de su comisión | No |
| Evaluar competencias | Todas | Todas | Solo inscripciones de su comisión | No |
| Guardar consolidados operativos | Sí | Sí | Sí, únicamente en su comisión | No |
| Consultar reportes consolidados | Sí | Sí | No | No |
| Publicar resultados por etapa | Sí | Sí | No | No |
| Configurar periodos de reclamación | Sí | Sí | No | No |
| Publicar respuestas a reclamaciones | Sí | Sí | No | No |
| Consultar resultados individuales | Público mediante código | Público mediante código | Público mediante código | Público mediante código |
| Descargar PDF consolidado publicado | Público | Público | Público | Público |
| Radicar reclamación | Público según etapa y fechas | Público según etapa y fechas | Público según etapa y fechas | Público mediante código |
| Registro y documentos públicos | Público | Público | Público | Público mediante código |

## Reglas de asociación

- Un usuario que tenga únicamente el rol `EVALUADOR` debe tener un `commissionId` válido.
- Los roles `ADMINISTRADOR` y `COMITE_CENTRAL` tienen alcance global y no requieren comisión.
- El `commissionId` se incluye como claim firmado en el JWT.
- Cambiar la comisión de un usuario revoca sus refresh tokens activos.
- Un evaluador recibe `403 Forbidden` cuando intenta acceder a otra comisión, a uno de sus perfiles o a una inscripción asociada a esos perfiles.
- El backend valida el alcance tanto en consultas como en escrituras, sin depender de los filtros de Angular.

## Rol de Psicología

- `PSICOLOGIA` puede consultar y registrar únicamente resultados de la prueba psicológica.
- No requiere asociación a una comisión y trabaja sobre la convocatoria seleccionada.
- Solo recibe aspirantes con resultado `ADMITIDO` en requisitos mínimos.
- Puede descargar el reporte PDF del perfil seleccionado o de todos los perfiles de la convocatoria.
- No tiene acceso a requisitos mínimos, hoja de vida, competencias ni publicación de resultados.

## Administración de la asociación

La asociación se establece al crear el usuario mediante `POST /api/users` y puede modificarse mediante:

```http
PATCH /api/users/{id}/commission
```

```json
{
  "commissionId": 1
}
```
