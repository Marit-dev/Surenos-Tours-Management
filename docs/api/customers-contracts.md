# Clientes — Fase 04B

Estas rutas usan las [convenciones comunes](catalog-conventions.md), incluidos parámetros, HTTP, errores, permisos, CSRF, auditoría e integración React. Ejemplos técnicos, sin datos de personas reales.

| Método | Ruta | Entrada | Éxito |
| --- | --- | --- | --- |
| GET | /api/customers | page, pageSize, search, isActive opcionales | 200 CatalogPage de CustomerResponse |
| GET | /api/customers/{id} | Guid | 200 CustomerResponse |
| POST | /api/customers | CustomerRequest | 201 CustomerResponse + Location |
| PUT | /api/customers/{id} | Guid y CustomerRequest | 200 CustomerResponse |
| PATCH | /api/customers/{id}/status | CatalogStatusRequest | 200 CustomerResponse |

## DTOs y validaciones

CustomerRequest: firstName y lastName obligatorios hasta 100 caracteres; phone obligatorio hasta 30; email opcional hasta 254 y formato EmailAddress. Se recortan espacios exteriores. Email ausente, null, vacío o solo espacios se normaliza a null. No se impone unicidad de email/teléfono, formato telefónico adicional ni campos personales nuevos.

POST/PUT:

```json
{"firstName":"Cliente","lastName":"De ejemplo","phone":"000-000-0000","email":"cliente@example.test"}
```

CustomerResponse:

```json
{"id":"00000000-0000-0000-0000-000000000001","firstName":"Cliente","lastName":"De ejemplo","phone":"000-000-0000","email":"cliente@example.test","isActive":true}
```

PATCH status: `{"isActive":false}`. PUT requiere todos los obligatorios y omitir email lo elimina (null); IsActive se conserva. El listado envuelve los DTO en items y añade page, pageSize y totalCount. No expone auditoría interna ni entidades relacionadas.

## Búsqueda y desactivación

search busca en FirstName, LastName, Phone y Email; orden LastName, FirstName e Id. Filtros y conteo se ejecutan en SQL Server según las convenciones comunes.

409 catalog_in_use si existe TransportService del cliente en Pending, Confirmed o InProgress, sin importar el estado de sus trayectos. Completed/Cancelled no bloquean. Se permite reactivar y se conserva todo el historial. **Política provisional pendiente de validación con el propietario**; no implica que se haya implementado programación de servicios o validación de clientes activos al asignar futuros servicios.

Administrator y Administrative pueden gestionar todas estas operaciones. No hay DELETE. Códigos: validation_failed, invalid_pagination, invalid_request, http_401, http_403, csrf_invalid, catalog_not_found, catalog_in_use, catalog_concurrency_conflict, database_unavailable e internal_error; significado y formato en las convenciones comunes.
