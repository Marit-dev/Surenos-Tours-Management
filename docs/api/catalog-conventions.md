# Convenciones de catálogos — Fase 04B

Contrato común de customers, drivers y vehicles. JSON camelCase. Todos requieren cookie de sesión y política ManageAdministration: Administrator y Administrative. POST/PUT/PATCH requieren además cookie CSRF y X-CSRF-TOKEN de GET /api/auth/csrf para la identidad actual. Renovarlo después de login/logout. No se devuelven tokens de sesión en JSON.

## Consultas

| Parámetro | Regla |
| --- | --- |
| page | Opcional; 1 por defecto; 1..100000 |
| pageSize | Opcional; 20 por defecto; 1..100 |
| search | Opcional; máximo 254 caracteres antes de recortar espacios exteriores |
| isActive | Opcional true/false; omitido incluye ambos estados |

Búsqueda literal con Contains traducido a SQL parametrizado y sensibilidad según la intercalación de SQL Server. %, _ y [ no son comodines. Filtrado antes de Count/Skip/Take, sin cargar todo en memoria. Orden estable con Id como desempate. Las páginas sin coincidencias conservan page y totalCount; no se corrige silenciosamente la página solicitada.

```json
{"items":[],"page":1,"pageSize":20,"totalCount":0}
```

## Respuestas y errores

GET, PUT y PATCH satisfactorios: 200 con DTO. POST: 201 con DTO y Location. POST crea activo; PUT reemplaza los datos editables conservando estado e identidad. PATCH status recibe `{"isActive":false}` o true, obligatorio y no nullable. No hay DELETE (405).

| HTTP / code | Condición |
| --- | --- |
| 400 validation_failed | Campos, longitud, formato, search excesivo o isActive ausente/null |
| 400 invalid_pagination | Paginación fuera de límites |
| 400 invalid_request | JSON o parámetros no compatibles con el tipo esperado |
| 401 http_401 | Sesión ausente, expirada o revocada |
| 403 http_403 | Rol sin permiso |
| 403 csrf_invalid | Mutación sin protección antifalsificación válida |
| 404 catalog_not_found | Guid válido inexistente |
| 404 http_404 | Ruta no encontrada o identificador que no sea Guid |
| 409 catalog_in_use | Desactivación con operaciones abiertas |
| 409 catalog_concurrency_conflict | El registro desapareció durante la escritura |
| 409 duplicate_license_plate | Placa duplicada; exclusivo de vehicles |
| 503 database_unavailable | Error SQL o indisponibilidad/bloqueo no resuelto |
| 500 internal_error | Fallo no previsto, sin detalles internos |

Errores application/problem+json; pueden incluir errors por nombre de propiedad y traceId. No depender del orden ni de la presencia de traceId.

```json
{"status":409,"title":"El registro tiene operaciones abiertas y no puede desactivarse.","code":"catalog_in_use","errors":null}
```

## Auditoría y concurrencia

Cada escritura satisfactoria genera un AuditLog con EntityType, EntityId, ActorUserId del usuario autenticado y evento de entidad Created/Updated/Activated/Deactivated. Description solo contiene «Operación de catálogo administrativo.»: no incluye nombre, correo, teléfono, licencia, placa ni payload. Modificación y auditoría se guardan en la misma transacción SQL; un fallo revierte ambos. Rechazos no generan eventos de cambio. Repetir un estado válido vuelve a auditarlo; no hay idempotency key.

La comprobación de operaciones abiertas y escritura de desactivación se realizan en transacción Serializable. No constituye un protocolo completo con las futuras asignaciones. Los catálogos carecen de rowversion: las ediciones concurrentes de datos siguen última escritura. Actualizar datos no sobrescribe IsActive ni metadatos de creación. No se borran entidades, servicios, trayectos ni relaciones históricas. La unicidad de placas se resuelve en SQL Server y se traduce a 409 incluso en carreras de inserción.

## Integración React (Fase 04C)

Usar /api del mismo origen, credentials same-origin y CSRF en mutaciones. Conservar filtros en URL, volver a page=1 al cambiarlos, cancelar lecturas obsoletas y paginar usando totalCount del servidor. Manejar carga/vacío/error, 401 como sesión perdida, 403 como permiso/CSRF y 409 sin perder datos editados. No reintentar escrituras automáticamente ni guardar credenciales en VITE_*, localStorage o logs. Esta fase no modifica React.

OpenAPI en /openapi/v1.json, solo Development: DTOs, respuestas, cookie SessionCookie y encabezado CSRF. [Informe](../administration/phase-04b-report.md) y [reglas](../database/business-rules.md).
