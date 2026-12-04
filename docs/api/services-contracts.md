# Servicios de transporte — API de Fase 05A

API privada del mismo origen. JSON camelCase. Sesión HttpOnly, política ManageOperations (Administrator/Administrative), CSRF en todas las mutaciones: cookie antifalsificación y X-CSRF-TOKEN obtenido de GET /api/auth/csrf para la identidad actual. Actor y privilegio Administrator proceden exclusivamente de la sesión. No hay DELETE ni PATCH genérico de estados.

## Representaciones

Las enumeraciones de cuerpos/respuestas se serializan actualmente como números: TripType OneWay=1/RoundTrip=2; Currency DOP=1/USD=2; LegType Outbound=1/Return=2; ServiceStatus y ServiceLegStatus Pending=1/Confirmed=2/InProgress=3/Completed=4/Cancelled=5. Los filtros query admiten nombres técnicos o valores definidos. Rechazados valores no definidos. React debe usar estos contratos, sin inferirlos de los textos de pantalla.

DateTimeOffset requiere ISO 8601 con segundos y zona explícita Z o ±HH:mm, hasta siete decimales de segundo. Se normaliza a UTC; se rechazan fechas sin zona en JSON y filtros. Presentación posterior en America/Santo_Domingo, independientemente de la zona del servidor. DueDate es DateOnly opcional yyyy-MM-dd y no representa un instante.

## Endpoints

| Método/ruta | Solicitud | Resultado |
| --- | --- | --- |
| GET /api/services | Filtros y paginación | 200 ServicePage |
| GET /api/services/{id} | Guid | 200 ServiceResponse o 404 |
| POST /api/services | ServiceRequest | 201 ServiceResponse y Location |
| PUT /api/services/{id} | ServiceRequest con rowVersion | 200; reemplaza datos/asignaciones de un servicio Pending |
| POST /api/services/{id}/confirm | rowVersion, dueDate opcional | 200; confirma y crea una cuenta por cobrar |
| POST /api/services/{id}/cancel | rowVersion, reason obligatorio | 200; cancelación conservadora |
| POST /api/services/{id}/legs/{legId}/start | rowVersion | 200; inicia trayecto |
| POST /api/services/{id}/legs/{legId}/complete | rowVersion | 200; completa trayecto |
| GET /api/services/availability | departureAt, arrivalAt, passengerCount, excludeLegId opcional | 200 AvailabilityResponse orientativa |

Los ids deben ser Guid y los trayectos pertenecer al itinerario actual del servicio. PUT es la operación de asignación/desasignación de borradores: no existe un endpoint adicional que duplique ese caso de uso. Reasignación posterior a confirmar bloqueada expresamente.

## ServiceRequest

Ejemplo de estructura; sustituir los identificadores por registros activos de la API. No es información real de la empresa.

```json
{
  "customerId": "11111111-1111-1111-1111-111111111111",
  "tripType": 1,
  "passengerCount": 2,
  "agreedAmount": 1250.50,
  "currency": 1,
  "legs": [{
    "legType": 1,
    "origin": "Origen de prueba",
    "destination": "Destino de prueba",
    "departureAt": "2031-01-01T10:00:00-04:00",
    "arrivalAt": "2031-01-01T11:00:00-04:00",
    "driverId": null,
    "vehicleId": null
  }]
}
```

PUT lleva además rowVersion (base64 de ocho bytes) de la última respuesta. No enviar código, estado, actor, cuenta, saldo ni ids de trayecto editables. El código lo genera el servidor. Cada asignación puede quedar parcialmente vacía mientras Pending; confirmar exige conductor y vehículo en cada trayecto. PUT conserva la identidad de cada tipo de trayecto existente y vuelve a validar todos los campos.

Reglas: customerId no vacío/existente/activo; pasajeros entero positivo; agreedAmount > 0, máximo 9999999999999999.99 y hasta dos decimales; DOP/USD. Uno o dos trayectos según tipo, sin duplicados. Origin/Destination obligatorios hasta 200 tras recortar. ArrivalAt > DepartureAt; Return.DepartureAt >= Outbound.ArrivalAt. IDs opcionales no pueden ser Guid.Empty. Recursos existentes, activos, con capacidad y sin solapamientos. Escribir y confirmar revalidan en SQL dentro del protocolo compartido.

Cambiar un borrador RoundTrip a OneWay retira el Return del itinerario actual, conserva su fila como Cancelled y lo devuelve en historicalLegs. Volver a RoundTrip reutiliza esa identidad de borrador con los nuevos datos; no se borra ninguna fila. Esta conservación no constituye un registro de cada versión de datos de un borrador.

## Respuestas y concurrencia

ServiceResponse incluye id, code, customerId, customerName, tripType, passengerCount, agreedAmount, currency, status, legs, accountReceivableId nullable, rowVersion, availableActions e historicalLegs. No incluye saldos ni un estado financiero supuesto. Cada LegResponse contiene id, legType, origin, destination, departureAt, arrivalAt, driverId/driverName, vehicleId/licensePlate y status. historicalLegs contiene trayectos retirados de borradores; legs contiene exactamente el itinerario actual, también cuando el servicio completo se cancela.

ServicePage: items, page, pageSize, totalCount. AvailableActions son acciones candidatas por estado y rol (edit, confirm, cancel, start, complete), no una autorización para saltar reglas. Debe examinarse también el estado/orden de los trayectos; toda acción puede rechazarse al revalidar.

Cada mutación requiere rowVersion salvo creación. Versión ausente/malformada: 400. Versión válida pero obsoleta: 409; volver a consultar, mostrar el conflicto y no sobrescribir silenciosamente. Repetir confirm mientras ya Confirmed y con cuenta consistente devuelve 200 sin nueva cuenta/auditoría ni versión. Start ya InProgress, Complete ya Completed y Cancel ya Cancelled tienen el mismo criterio de no duplicar efectos. Deben suministrar un token sintácticamente válido; se acepta el token anterior de ese reintento. Confirmar de nuevo tras avanzar a InProgress/Completed se rechaza, sin efectos.

Confirm recibe dueDate opcional, no modifica una cuenta existente al repetirse. Cancel requiere reason no vacío de hasta 500 caracteres, conservado en auditoría y, cuando aplica, VoidReason de la cuenta; no introducir información personal innecesaria ni secretos. Administrator es obligatorio si el estado actual es Confirmed. Pending permite ambos roles. No hay devoluciones ni anulación automática de movimientos.

## Filtros

page 1..100000 (defecto 1), pageSize 1..100 (defecto 20), search hasta 254 antes de recortar. Búsqueda literal parametrizada por Code, nombre/apellido de cliente y origen/destino de cualquier trayecto. Status, CustomerId, TripType y Currency opcionales. from/to opcionales con offset; si están ambos, from < to. Coincide un servicio cuando al menos uno de sus trayectos satisface ArrivalAt > from y DepartureAt < to (se omite cada límite ausente). Los trayectos históricos también conservan información programada consultable. Una ida y vuelta cuenta una sola vez. Total filtrado antes de Skip/Take; orden CreatedAt descendente, Id como desempate. Las páginas vacías no corrigen silenciosamente la solicitud.

AvailabilityResponse: drivers [{id,label}], vehicles [{id,licensePlate,description,capacity}]. Solo activos, vehículos con capacidad >= passengerCount. Intervalo semiabierto; permite consecutivos. excludeLegId excluye solo ese trayecto de la consulta orientativa, no de las comprobaciones al guardar. No reserva recursos ni garantiza disponibilidad futura.

## Errores

application/problem+json del transporte existente, con code, title y errors/traceId cuando corresponda; nunca SQL o trazas internas. 400: validation_failed, invalid_itinerary, invalid_version o invalid_request. 401: http_401. 403: http_403/csrf_invalid/forbidden. 404: service_not_found, leg_not_found o http_404. 409: inactive_customer, inactive_driver, inactive_vehicle, insufficient_capacity, incomplete_assignment, resource_unavailable, service_concurrency_conflict, invalid_service_state, financial_activity, financial_integrity, service_uniqueness_conflict. 503 database_unavailable: SQL, espera de bloqueo o interbloqueo; no se reintentan escrituras automáticamente.

Los catálogos mantienen sus contratos y añaden 409 vehicle_capacity_in_use al reducir capacidad incompatible con reservas abiertas. Las reglas de desactivación existentes siguen vigentes, ahora coordinadas con servicios.

OpenAPI describe los nueve endpoints, DTO, respuestas, cookie y CSRF en Development. [Ciclo de vida](../transport/service-lifecycle.md) · [Concurrencia](../transport/availability-and-concurrency.md).
