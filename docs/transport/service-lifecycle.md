# Ciclo de vida — Fase 05A

Un TransportService representa el precio completo de ida o ida y vuelta, con cliente particular, pasajeros y DOP/USD. Un servicio RoundTrip no son dos servicios ni genera dos cuentas. Se reutilizan las entidades, enumeraciones, IDs, UTC y rowversion existentes. Domain sigue independiente de EF Core e Identity. No se cambia el esquema.

## Transiciones implementadas

| Servicio | Operación | Resultado |
| --- | --- | --- |
| Pending | PUT completo | Pending; revalida itinerario, cliente, precio y recursos |
| Pending | Confirm | Confirmed; trayectos Confirmed y cuenta creada atómicamente |
| Pending | Cancel con motivo | Cancelled; trayectos Cancelled, sin actividad financiera vigente |
| Confirmed | Start de Outbound | InProgress |
| Confirmed | Cancel con motivo y Administrator | Cancelled; cuenta anulada si no hay actividad/obligaciones vigentes |
| InProgress | Complete de un trayecto iniciado | Continúa InProgress mientras quede otro trayecto |
| InProgress | Start de Return tras completar Outbound | InProgress |
| InProgress | Complete del último trayecto | Completed |

Pending/Cancelled no pueden iniciar trayectos; no se completa un trayecto no iniciado. No se permite cancelar InProgress/Completed ni reactivar Cancelled. Las repeticiones en el estado objetivo no repiten auditoría o efectos; otras transiciones inválidas devuelven conflicto. rowVersion identifica el agregado completo y se actualiza también al cambiar trayectos.

No existe CRUD arbitrario de estados. Tras confirmar quedan bloqueados cliente, moneda, precio, tipo, itinerario y reasignaciones. La opción de reasignación controlada posterior se pospone expresamente para evitar invalidar compromisos operativos en esta versión. Antes de confirmar se asigna o desasigna por PUT completo.

Cambiar tipo en Pending conserva las filas: al pasar a OneWay un Return previo queda Cancelled en historicalLegs, fuera del itinerario/reservas. Al volver a RoundTrip puede reutilizarse la fila de borrador; no se guarda cada revisión previa de lugares/horarios. Se audita la edición. No hay eliminación física de servicios ni de trayectos.

## Confirmación atómica

Application valida dentro de la transacción estado Pending, cliente activo, itinerario, recursos completos y activos, capacidad y disponibilidad. Domain confirma servicio y trayectos. Se crea AccountReceivable con importe y moneda del servicio, DueDate opcional, y se registran eventos de confirmación y creación de cuenta. SaveChanges y commit son únicos; un fallo de cuenta o auditoría revierte todo. El UNIQUE existente de TransportServiceId es una defensa adicional, no el mecanismo único de concurrencia.

No se crea IncomeTransaction ni se interpreta la cuenta como ingreso cobrado. No se devuelven saldos falsos ni se calcula estado financiero. Confirm repetido mientras Confirmed comprueba cuenta no anulada, importe y moneda, devolviendo el recurso sin duplicar efectos. No se modifica vencimiento en un reintento.

## Cancelación provisional y conservadora

Pendiente de validar con el propietario:

- Ambos roles cancelan Pending sin movimientos vigentes. Para Confirmed, solo Administrator y cuenta consistente, vigente y sin cobros.
- Se buscan ingresos directos o vinculados a su cuenta, gastos directos o vinculados mediante cuentas por pagar (incluso si esa cuenta ya está anulada), y cuentas por pagar activas. Cualquiera vigente bloquea la operación. Se respeta el vínculo canónico; no se ignoran cobros porque TransportServiceId directo sea null.
- Cuando procede, se anula la cuenta por cobrar, se cancelan trayectos/servicio y se registra el motivo y auditoría en la misma transacción. Se conserva importe, moneda, vencimiento, IDs y relaciones históricas.
- No se elimina ni se anula automáticamente un ingreso/gasto/cobro/pago, no se devuelve dinero y no se resuelven obligaciones financieras pendientes.

Auditoría explícita: TransportServiceCreated/Updated/Confirmed/Cancelled/Progressed/Completed, ServiceLegAssigned/Started/Completed y AccountReceivableCreated/Voided. Actor de sesión. Descripciones genéricas sin nombres, teléfonos, direcciones de viaje ni payload, salvo motivo obligatorio y acotado de cancelación. Los reintentos idempotentes no producen otro evento.

## Requerimientos y pendientes

Confirmados: clientes particulares, recursos propios, precio por servicio completo, ida/vuelta como un servicio, DOP/USD y una cuenta automática al confirmar. Políticas provisionales: código, consecutivos sin margen, cancelación restringida, edición posterior bloqueada, bloqueo global conservador. Pendientes: validación con propietario, reasignación tras confirmar, preparación/traslados/mantenimiento, anticipos/abonos y sobrepagos, devoluciones, reportes financieros e interfaz React de Fase 05B.
