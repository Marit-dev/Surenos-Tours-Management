# API de reportes — Fase 07

Endpoints GET de solo lectura bajo `/api/reports`. Requieren la política `ReadReports` (Administrator y Administrative) y no modifican datos. Los totales se calculan en SQL sobre todo el conjunto filtrado, nunca sobre la página visible. Paginación: `page` de 1 a 100000 y `pageSize` de 1 a 100 (20 por defecto); `search`, hasta 254 caracteres, sin distinguir mayúsculas según la intercalación de SQL Server.

## GET `/reports/services`

Filtros: `page`, `pageSize`, `search` (código o nombre del cliente), `status` (1 a 5), `customerId`, `currency`, `from` y `to` (`AAAA-MM-DD`, inclusive, sobre la fecha programada de la ida). Sin `from` ni `to` no se aplica período.

Respuesta `ServiceReport`: `items[]` con `id`, `code`, `customerId`, `customerName`, `tripType`, `scheduledAt`, `status`, `agreedAmount` y `currency`, más `page`, `pageSize`, `totalCount` y `totals[]` por moneda con `count`, `cancelledCount` y `agreedAmount`. Este último excluye los servicios cancelados. Un servicio de ida y vuelta aparece una sola vez. Orden: fecha programada descendente.

## GET `/reports/cash-flow`

Filtros: `currency` (obligatorio), `from`, `to` (por defecto, el mes actual), `type` (`1` ingresos, `2` gastos), `search` (descripción, código de servicio o categoría), `page` y `pageSize`. Sin `currency` devuelve 400: el flujo nunca combina monedas. `page × pageSize` no puede superar 10000.

Respuesta `CashFlowReport`: `from`, `to`, `currency`, `income`, `expense`, `netCashFlow`, `incomeCount` y `expenseCount` del conjunto filtrado, y el detalle paginado en `items[]` con `id`, `type`, `amount`, `paymentMethod`, `occurredAt`, `description`, `serviceId`, `serviceCode`, `categoryName` y `accountId`. Los movimientos anulados no aparecen ni suman. El servicio de un cobro o pago se obtiene a través de su cuenta.

## GET `/reports/accounts-receivable` y `/reports/accounts-payable`

Filtros: `search` (cliente o acreedor, concepto o código de servicio), `currency`, `status` (1 Pendiente, 2 Parcialmente pagada, 3 Pagada, 4 Anulada), `overdue` (`true` o `false`), `dueFrom` y `dueTo` (fechas de calendario, sin conversión de zona), `page` y `pageSize`. Devuelve 400 si `dueFrom` es posterior a `dueTo`.

Respuesta `AccountReport`: `items[]` con `id`, `counterparty`, `concept`, `serviceId`, `serviceCode`, `originalAmount`, `totalPaid`, `outstandingBalance`, `dueDate`, `isOverdue`, `status` y `currency`; además `totalCount` y `totals[]` por moneda con `count`, `originalAmount`, `totalPaid`, `outstandingBalance` y `overdueBalance`.

- `totalPaid` suma solo los cobros o pagos vigentes de la cuenta, obtenidos de una tabla derivada agrupada que se une una vez por cuenta.
- El saldo de una cuenta anulada se informa como 0 y la cuenta queda fuera de los totales; sigue apareciendo en la lista con estado Anulada.
- `isOverdue` exige cuenta vigente, saldo mayor que cero y vencimiento anterior a la fecha actual dominicana.
- Orden: vigentes primero, luego vencimiento ascendente (las cuentas sin vencimiento al final) y fecha de creación.

La clasificación de estados reutiliza `FinancialManagement.Status` de la Fase 06A, de modo que el reporte y las pantallas financieras coinciden.

## Validación y límites

Los cinco endpoints de Reporting se ejecutaron contra SQL Server real, incluidos los cuatro reportes. Se comprobaron respuestas HTTP JSON reales, propiedades camelCase, enums numéricos, fechas, valores null, totales invariantes entre páginas y correspondencia de cada cuenta con su ficha financiera. Los agregados conservan `decimal` en SQL; la prueba de centavos confirma ingresos 10.30, gastos 0.10 y flujo 10.20, también al consultar otra página. Los 400 por filtros y fechas extremas, 401 anónimo y 403 sin roles autorizados están cubiertos por pruebas HTTP.

Los saldos de estos reportes son actuales y no dependen de un período de movimientos. En una cuenta anulada el reporte devuelve saldo exigible cero; la ficha financiera conserva su neto nominal histórico como no exigible. Esta diferencia es intencional y ambos excluyen la cuenta de saldos pendientes vigentes.

Las series diarias usan UTC−04:00 sobre instantes almacenados en UTC, coherente con la presentación actual en Santo Domingo. Sin exportación CSV ni selector específico de cliente; la búsqueda de servicios por nombre funciona y la API conserva `customerId`. El flujo limita `page × pageSize` a 10000. Las lecturas compuestas no prometen un snapshot atómico frente a escrituras concurrentes, igual que las consultas financieras existentes. No se modifican transacciones de escritura ni políticas financieras. [Informe de validación](../reporting/phase-07-report.md).
