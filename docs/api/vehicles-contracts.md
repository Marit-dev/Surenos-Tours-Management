# Vehículos — Fase 04B

Estas rutas usan las [convenciones comunes](catalog-conventions.md), incluidos parámetros, HTTP, errores, permisos, CSRF, auditoría e integración React. Ejemplos técnicos, sin activos reales de la empresa.

| Método | Ruta | Entrada | Éxito |
| --- | --- | --- | --- |
| GET | /api/vehicles | page, pageSize, search, isActive opcionales | 200 CatalogPage de VehicleResponse |
| GET | /api/vehicles/{id} | Guid | 200 VehicleResponse |
| POST | /api/vehicles | VehicleRequest | 201 VehicleResponse + Location |
| PUT | /api/vehicles/{id} | Guid y VehicleRequest | 200 VehicleResponse |
| PATCH | /api/vehicles/{id}/status | CatalogStatusRequest | 200 VehicleResponse |

## DTOs y validaciones

VehicleRequest: licensePlate obligatoria hasta 20 caracteres tras normalizar; se recortan extremos y convierte a mayúsculas invariantes, conservando guiones/espacios interiores. Description obligatoria hasta 200; capacity entero positivo (1..int.MaxValue). No se agregan reglas de matrícula de un país ni campos avanzados de flota.

POST/PUT:

```json
{"licensePlate":" prueba-001 ","description":"Vehículo de ejemplo","capacity":12}
```

VehicleResponse:

```json
{"id":"00000000-0000-0000-0000-000000000003","licensePlate":"PRUEBA-001","description":"Vehículo de ejemplo","capacity":12,"isActive":true}
```

PATCH status: `{"isActive":false}`. PUT requiere los datos completos y conserva estado/identidad. Listado: items con estos DTO más page, pageSize y totalCount. Sin entidades relacionadas ni metadatos internos.

## Búsqueda, unicidad y desactivación

search busca LicensePlate y Description; orden LicensePlate e Id. Total y filtros se calculan en SQL Server.

409 duplicate_license_plate en POST/PUT para placa repetida. Se reutiliza el índice único existente: sin comprobación previa vulnerable a carreras, también se controla la inserción concurrente perdedora. La escritura rechazada no deja entidad ni auditoría parcial. El CHECK de capacidad existente sigue vigente; no hay migración.

409 catalog_in_use si está asignado a un ServiceLeg Pending, Confirmed o InProgress de un TransportService no Cancelled. Trayectos Completed/Cancelled no bloquean. Un servicio Cancelled no bloquea aunque conserve trayectos pendientes; un servicio Completed con trayecto abierto sí bloquea por precaución. Se permite reactivar y se conservan las relaciones históricas.

**Política provisional pendiente de validación con el propietario**. No se implementan programación, disponibilidad horaria ni coordinación de asignaciones concurrentes; ver pendientes de Fase 05.

Administrator y Administrative pueden gestionar todas las rutas. No hay DELETE. Códigos: validation_failed, invalid_pagination, invalid_request, http_401, http_403, csrf_invalid, catalog_not_found, duplicate_license_plate, catalog_in_use, catalog_concurrency_conflict, database_unavailable e internal_error; significado/formato en convenciones comunes.
