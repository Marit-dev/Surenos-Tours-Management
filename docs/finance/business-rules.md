# Reglas financieras — Fase 06A

Se reutilizan las cinco entidades financieras existentes, TransportService y AuditLog. Sin cambios de esquema, tablas, migraciones ni dependencias. Domain sigue independiente de EF Core, Identity y ASP.NET. Se agregan únicamente métodos de categoría y actualización de metadatos de cuenta para reflejar cambios del libro en rowversion.

## Obligación y dinero

- Una cuenta por cobrar es una obligación del cliente, creada una sola vez al confirmar el servicio; confirmar continúa sin crear ingresos.
- Una cuenta por pagar es una obligación de la empresa, con acreedor textual. Crearla no registra gastos. Puede ser independiente o estar asociada a un servicio no cancelado.
- Un cobro es exactamente un IncomeTransaction; un pago es exactamente un ExpenseTransaction. No existen tablas ni movimientos duplicados para abonos.
- Importe positivo decimal(18,2), sin redondeo implícito. DOP y USD se calculan por separado, sin conversión. Todo abono lleva la moneda de su cuenta.
- Total pagado/cobrado = SUM del importe de todos los movimientos vigentes de esa cuenta. Saldo neto = importe original menos ese total. Nunca se acepta ni persiste un saldo suministrado por HTTP. Anulados no participan en la suma.
- Pendiente: total cero; Parcialmente pagada: total entre cero e importe; Pagada: saldo cero; Anulada: IsVoided, con precedencia sobre los demás estados. En una cuenta anulada el neto nominal se conserva en la respuesta como dato histórico, no exigible ni sumable como pendiente.
- Vencida: cuenta vigente con saldo y dueDate anterior al día actual de Santo Domingo. Vencimiento opcional, calendario sin UTC. occurredAt es instante explícito, normalizado a UTC.

## Asociaciones y ciclo de vida

Un movimiento es independiente, directo a servicio o mediante una cuenta. Las dos referencias financieras son mutuamente excluyentes; el servicio de un abono se deriva de su cuenta. Las consultas por servicio usan ambas rutas sin duplicar filas.

Los cobros después de confirmar se permiten antes, durante y después del viaje, incluyendo abonos y anticipos sobre la obligación confirmada. La cuenta y el servicio deben conservar importe/moneda y un estado operativo compatible. No se admiten cobros en cuentas anuladas ni operaciones nuevas de dinero/obligaciones sobre servicios cancelados.

Política provisional conservadora: no se aceptan ingresos directos con servicio. Si existe cuenta se debe usar collections; si es Pending se debe confirmar antes. El modelo no clasifica otros conceptos de ingreso frente al precio acordado y no se infiere esa distinción de una descripción libre. Anticipos previos a confirmar e ingresos adicionales directos quedan pendientes de validación empresarial y de un contrato inequívoco. No se introduce una asociación ambigua para aparentar soporte.

Gastos directos y obligaciones pueden asociarse a Pending para costos preparatorios, o a servicios Confirmed/InProgress/Completed. Esa actividad vigente bloquea cancelar el servicio, de acuerdo con la política existente. No se cambian las restricciones de reasignación ni de cancelación operativa.

## Correcciones, categorías y permisos

Ambos roles existentes consultan y registran. Solo Administrator anula, con motivo obligatorio y auditoría; no hay DELETE ni edición de movimientos/importes registrados. Corrección provisional: anulación y registro nuevo, sin devoluciones automáticas.

No se anula una cuenta con movimientos vigentes. La anulación de un abono recupera el saldo mediante el cálculo derivado y cambia la versión de cuenta. La cuenta por cobrar activa no se anula de forma independiente, incluido un servicio Completed: se conserva el ciclo de vida de Fase 05A y cualquier ajuste de ese caso requiere validación. La cancelación permitida del servicio anula su cuenta de forma coordinada. Repetir una anulación reconocida no agrega auditoría ni modifica versiones.

Las categorías solo tienen nombre y estado. Se editan, activan y desactivan sin eliminar; no hay seeds ni unicidad de nombre agregada. Una categoría debe existir y estar activa al registrar gasto o pago, dentro de la transacción. Desactivarla después conserva las referencias históricas y no impide anular un gasto anterior. Sin rowversion en la tabla, las actualizaciones de categoría siguen la política de catálogo serializada y de último escritor; no se promete control optimista inexistente.

## Transacción común e integridad

Todos los escritores financieros, incluso categorías, usan el mismo Serializable y applock Exclusive/Transaction **SurenosTours.Operations** de operaciones/catálogos. Se adquiere antes de cargar entidades, validar servicio, categoría y saldo; se limpia el ChangeTracker del middleware y se releen los datos. No hay otro bloqueo independiente ni reintentos automáticos.

El registro del movimiento, cambio de metadatos/rowversion de cuenta y auditoría se guardan y confirman juntos. Una falla en cualquiera revierte el conjunto. El saldo del abono se consulta bajo ese bloqueo; dos solicitudes no pueden consumir el mismo saldo. rowVersion de cuenta es obligatorio para cobros/pagos; para anular se usa el del registro objetivo. Cada cambio de libro modifica la cuenta aun cuando no persista un saldo. EF mantiene además sus tokens originales.

Las carreras con cancelación se resuelven en ese mismo orden: o se registra la actividad y la cancelación se rechaza, o se cancela primero y el registro se rechaza. Una desactivación de categoría posterior a un gasto válido puede coexistir con ese gasto histórico; si gana antes, la creación falla. No se confunde esa secuencia válida con pérdida de integridad.

Las consultas de cuenta proyectan el SUM completo en SQL. Filtros y páginas también se aplican en SQL; ninguna página parcial determina un saldo. Lecturas de listado y conteo no son snapshots garantizados frente a escrituras concurrentes; una mutación siempre relee bajo el bloqueo. El bloqueo global limita el paralelismo, pero conserva el protocolo aprobado. SQL externo que lo omita queda fuera de esa garantía; no escribir movimientos directamente en producción.

## Fuera de alcance

Sin facturación fiscal, doble partida, impuestos especializados, bancos, conciliación, cambios de moneda, proveedores nuevos, nómina, combustible especializado, reembolsos ni reportes avanzados. No hay idempotency key para altas independientes: consultar el resultado antes de repetir tras una desconexión. Los motivos/descripciones no deben contener secretos ni información personal innecesaria.

[Contratos de React/API](../api/financial-contracts.md) · [informe y pruebas](phase-06a-report.md).
