# Disponibilidad y concurrencia — Fase 05A

Actualización Fase 06A: categorías y todas las escrituras financieras implementadas adquieren este mismo bloqueo antes de validar servicios, cuentas, saldos y referencias. Se mantiene el orden Serializable → SurenosTours.Operations → recarga → validación → movimiento/versión/auditoría → commit. El requisito financiero descrito históricamente más abajo queda satisfecho por los escritores de esta API; no se extiende a SQL externo. [Reglas financieras](../finance/business-rules.md).

## Reservas

Los ServiceLeg Pending, Confirmed e InProgress con DriverId/VehicleId asignado reservan esos recursos si el servicio no está Cancelled. Completed/Cancelled no reservan, aunque se mantiene el historial. Un servicio Completed con trayecto indebidamente abierto sigue tratándose conservadoramente como reserva, igual que en Fase 04B.

Solapamiento: ExistingDeparture < RequestedArrival AND ExistingArrival > RequestedDeparture. Los intervalos son semiabiertos: llegada exactamente igual a la siguiente salida está permitida. No se agregan márgenes de preparación, mantenimiento ni traslados entre lugares. Se validan pasajeros contra Capacity. Una ida/vuelta completa obliga a Return.DepartureAt >= Outbound.ArrivalAt y por ello sus trayectos no se solapan entre sí.

La consulta availability es orientativa y sin bloqueo/reserva. Guardar, editar y confirmar consultan de nuevo dentro de la transacción. Al editar se excluye el propio servicio de los conflictos SQL; su itinerario completo se valida a la vez y no puede contener solapamientos propios. La consulta orientativa permite excluir únicamente un legId. Los instantes se comparan con DateTimeOffset, nunca usando la zona del servidor; salida UTC y presentación futura America/Santo_Domingo.

## Protocolo común de escritores

Todas las creaciones, ediciones, confirmaciones, cancelaciones y transiciones de servicios, y todas las escrituras de los tres catálogos, siguen este orden:

1. Abrir una transacción SQL Server Serializable en el ApplicationDbContext de la solicitud.
2. Adquirir sys.sp_getapplock Exclusive, LockOwner Transaction, Resource SurenosTours.Operations, timeout 10000 ms. Se usa el principal public por defecto: mismo espacio de nombres dentro de la misma base.
3. Limpiar entidades que pudiera haber cargado el middleware antes del bloqueo; cargar de nuevo servicio, cliente y recursos relevantes. La desactivación/capacidad consulta reservas dentro de este límite. Los catálogos preservan su política de edición de datos sin rowversion; los campos detached permitidos no sobrescriben IsActive al editar.
4. Validar estado, versión y reglas. Ejecutar mutaciones, cuenta y auditoría mediante una única unidad de trabajo; persistir y confirmar. Si falla una regla o excepción, dispose de la transacción revierte todo y libera el bloqueo.

El bloqueo común es único y se adquiere antes de leer datos operativos. No se mezclan bloqueos por servicio/recurso con órdenes variables ni se anida el bloqueo de administración de usuarios. La sesión se valida antes de entrar al caso de uso. El bloqueo funciona entre procesos/instancias de la aplicación conectadas a la misma base, no es un SemaphoreSlim en memoria. El aislamiento y la consulta de reservas no se presentan como sustitutos del protocolo compartido.

Protege inserciones concurrentes incompatibles y asignaciones por PUT; creación frente a desactivación del cliente; asignación frente a desactivación de conductor/vehículo; reducción de capacidad frente a pasajeros de asignaciones abiertas; confirmaciones simultáneas y cuentas duplicadas. Desactivar sigue rechazándose ante operaciones abiertas. Reducir capacidad se rechaza con vehicle_capacity_in_use si existe un trayecto abierto de servicio no cancelado con más pasajeros. Se valida también al crear/asignar/confirmar. No se altera silenciosamente un servicio para hacer caber una nueva capacidad.

## Versión, códigos y reintentos

Cada solicitud modificadora de servicio aporta el rowVersion SQL existente en base64 (ocho bytes). La comparación ocurre después del bloqueo y la recarga; cada cambio de trayecto toca el agregado. EF también usa su token original al actualizar. Un token obsoleto devuelve service_concurrency_conflict y exige releer. Las repeticiones reconocidas en el estado objetivo se resuelven sin nuevo SaveChanges efectivo/auditoría; confirmar no crea otra cuenta.

Código provisional: SRV- más 26 dígitos hexadecimales de un Guid aleatorio, convertido a mayúsculas, longitud total 30. No es correlativo ni fiscal. El índice UNIQUE existente garantiza que nunca se guarden dos códigos iguales; una colisión, aunque improbable, se rechaza y revierte con service_uniqueness_conflict. No se usa COUNT/MAX + 1 ni se depende solo de probabilidades para integridad.

No hay reintentos automáticos de escrituras, SQL execution strategy ni bucles que puedan duplicar auditoría. SQL deadlock 1205, timeout o applock negativo devuelven el 503 genérico existente, sin detalles internos. El cliente debe releer antes de decidir reintentar; creación sin idempotency key requiere consultar el resultado porque una desconexión posterior al commit puede ser ambigua. Confirm/start/complete/cancel tienen reintento de efecto reconocido; PUT requiere versión actual.

## Límites

La serialización global sacrifica paralelismo para esta aplicación pequeña; puede limitar el rendimiento y producir espera de hasta diez segundos. Listados, detalles y availability son lecturas orientativas; no prometen una instantánea entre todas sus consultas ni un bloqueo de reservas. Las páginas se acotan a cien; las proyecciones realizan consultas adicionales por servicio para nombres y cuenta, optimizables si crece el volumen.

El protocolo protege escritores de esta API. SQL directo, herramientas externas y futuros módulos que omitan el mismo bloqueo pueden romper invariantes; deberán restringirse en producción. El futuro registro/anulación de movimientos financieros debe integrarse en este protocolo o en un orden compatible: rowversion de cuenta no detecta por sí sola inserciones de cobros y no resuelve sobrepagos. No hay una promesa de integridad ante escrituras externas arbitrarias.

**Requisito para las siguientes fases financieras:** toda escritura de cobros, pagos, ingresos, gastos, cuentas o anulaciones que afecte la confirmación/cancelación de servicios deberá coordinarse con el bloqueo transaccional **SurenosTours.Operations** antes de leer y validar el estado operativo/financiero. No debe agregarse un escritor independiente que valide primero y persista después fuera de ese protocolo. Un diseño futuro con bloqueos más específicos deberá demostrar y probar su compatibilidad y orden de adquisición antes de sustituirlo. Esto es un requisito de integración pendiente, no una garantía de módulos financieros ya implementados.

Las pruebas relacionales usan conexiones opt-in a master y bases nuevas con GUID, nunca SurenosToursManagementDev. Incluyen carreras reales de reservas, PUT de asignación, confirmaciones, desactivación y capacidad; comprueban estado final y efectos únicos, no solo códigos HTTP. También verifican rollback ante fallos de auditoría y cuenta. [Informe](phase-05a-report.md).
