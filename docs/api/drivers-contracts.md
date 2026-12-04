# Conductores — Fase 04B

Estas rutas usan las [convenciones comunes](catalog-conventions.md), incluidos parámetros, HTTP, errores, permisos, CSRF, auditoría e integración React. Ejemplos técnicos, sin datos personales reales.

| Método | Ruta | Entrada | Éxito |
| --- | --- | --- | --- |
| GET | /api/drivers | page, pageSize, search, isActive opcionales | 200 CatalogPage de DriverResponse |
| GET | /api/drivers/{id} | Guid | 200 DriverResponse |
| POST | /api/drivers | DriverRequest | 201 DriverResponse + Location |
| PUT | /api/drivers/{id} | Guid y DriverRequest | 200 DriverResponse |
| PATCH | /api/drivers/{id}/status | CatalogStatusRequest | 200 DriverResponse |

## DTOs y validaciones

DriverRequest: firstName y lastName obligatorios hasta 100 caracteres; phone obligatorio hasta 30; licenseNumber obligatorio hasta 50. Se recortan espacios exteriores. No se impone unicidad de licencia/teléfono ni vencimientos, nómina o gestión documental.

POST/PUT:

```json
{"firstName":"Conductor","lastName":"De ejemplo","phone":"000-000-0000","licenseNumber":"PRUEBA-001"}
```

DriverResponse:

```json
{"id":"00000000-0000-0000-0000-000000000002","firstName":"Conductor","lastName":"De ejemplo","phone":"000-000-0000","licenseNumber":"PRUEBA-001","isActive":true}
```

PATCH status: `{"isActive":false}`. PUT conserva estado e identidad y requiere los campos obligatorios completos. El listado envuelve DTO en items con page, pageSize y totalCount. Sin entidades relacionadas ni metadatos internos de auditoría.

## Búsqueda y desactivación

search busca en FirstName, LastName, Phone y LicenseNumber; orden LastName, FirstName e Id. Filtrado y total en SQL Server conforme a las convenciones comunes.

409 catalog_in_use si está asignado a un ServiceLeg en Pending, Confirmed o InProgress de un TransportService que no esté Cancelled. Trayectos Completed/Cancelled no bloquean; un servicio Cancelled no bloquea aunque conserve trayectos pendientes. Si un servicio Completed conserva un trayecto abierto, se bloquea por precaución hasta resolver la inconsistencia. Se permite reactivar y se preservan las asignaciones históricas.

**Política provisional pendiente de validación con el propietario**. No se implementa programación ni coordinación de asignaciones concurrentes. Ver pendientes de Fase 05 en reglas de negocio.

Administrator y Administrative pueden gestionar todo el recurso. No hay DELETE. Códigos: validation_failed, invalid_pagination, invalid_request, http_401, http_403, csrf_invalid, catalog_not_found, catalog_in_use, catalog_concurrency_conflict, database_unavailable e internal_error; significado/formato en las convenciones comunes.
