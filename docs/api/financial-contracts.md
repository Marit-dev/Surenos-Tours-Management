# API financiera — Fase 06A

API privada `/api`, JSON camelCase y enumeraciones numéricas. Se reutilizan cookie HttpOnly, revocación de sesión y CSRF de Fase 03. Toda mutación requiere cookie antifalsificación y `X-CSRF-TOKEN` vigente obtenido de `/api/auth/csrf`. Actor y rol proceden exclusivamente de la sesión. No guardar tokens/cookies en almacenamiento web ni reintentar escrituras automáticamente.

## Endpoints

| Método y ruta | Contrato de entrada | Respuesta |
| --- | --- | --- |
| GET `/expense-categories` | page, pageSize, search, isActive | FinancialPage de CategoryResponse |
| GET `/expense-categories/{id}` | Guid | CategoryResponse |
| POST `/expense-categories` | CategoryRequest | 201 CategoryResponse |
| PUT `/expense-categories/{id}` | CategoryRequest | CategoryResponse |
| PATCH `/expense-categories/{id}/status` | isActive boolean obligatorio | CategoryResponse |
| GET `/incomes` | Filtros de movimientos | FinancialPage de MovementResponse |
| GET `/incomes/{id}` | Guid | MovementResponse |
| POST `/incomes` | IncomeRequest | 201 FinancialWriteResponse |
| POST `/incomes/{id}/void` | VoidFinancialRequest | FinancialWriteResponse |
| GET `/expenses` | Filtros de movimientos | FinancialPage de MovementResponse |
| GET `/expenses/{id}` | Guid | MovementResponse |
| POST `/expenses` | ExpenseRequest | 201 FinancialWriteResponse |
| POST `/expenses/{id}/void` | VoidFinancialRequest | FinancialWriteResponse |
| GET `/accounts-receivable` | Filtros de cuentas | FinancialPage de AccountResponse |
| GET `/accounts-receivable/{id}` | Guid | AccountResponse |
| POST `/accounts-receivable/{id}/collections` | CollectionRequest | 201 FinancialWriteResponse |
| POST `/accounts-receivable/{id}/void` | VoidFinancialRequest | FinancialWriteResponse, sujeto al ciclo de vida |
| GET `/accounts-payable` | Filtros de cuentas | FinancialPage de AccountResponse |
| GET `/accounts-payable/{id}` | Guid | AccountResponse |
| POST `/accounts-payable` | PayableRequest | 201 FinancialWriteResponse |
| POST `/accounts-payable/{id}/payments` | PaymentRequest | 201 FinancialWriteResponse |
| POST `/accounts-payable/{id}/void` | VoidFinancialRequest | FinancialWriteResponse |

Son 22 endpoints. Las altas devuelven Location al recurso creado. No hay DELETE, edición de importes/movimientos ni POST de cuenta por cobrar manual. El historial paginado de una cuenta se consulta mediante `/incomes?accountId={id}` o `/expenses?accountId={id}`; son los mismos movimientos, sin duplicar recursos ni endpoints de registro.

## Solicitudes

Los contratos financieros rechazan miembros JSON desconocidos: no enviar estado, saldo, actor, IDs generados ni asociaciones adicionales. Todos los importes son decimal positivo, máximo 9999999999999999.99 y hasta dos decimales, sin redondeo automático. Los Guid opcionales deben omitirse o ser null, nunca Guid.Empty.

| Contrato | Campos |
| --- | --- |
| CategoryRequest | name obligatorio, recortado, hasta 100 |
| IncomeRequest | amount, currency, paymentMethod, occurredAt, description; transportServiceId opcional sujeto a la política conservadora descrita abajo |
| ExpenseRequest | Campos monetarios anteriores, expenseCategoryId obligatorio, transportServiceId opcional |
| CollectionRequest | amount, currency, paymentMethod, occurredAt, description y rowVersion **de la cuenta** |
| PaymentRequest | Campos de CollectionRequest y expenseCategoryId obligatorio |
| PayableRequest | creditorName obligatorio hasta 200; description hasta 500; amount, currency; dueDate y transportServiceId opcionales |
| VoidFinancialRequest | rowVersion **del registro que se anula** y reason obligatorio hasta 500 |

description es obligatoria, recortada y hasta 500 caracteres. occurredAt requiere ISO 8601 con segundos y zona explícita Z o ±HH:mm; se normaliza a UTC y se rechazan años anteriores a 1900. No se infiere la zona del servidor. dueDate es calendario `YYYY-MM-DD`, sin conversión UTC. No se impone una política adicional de conciliación por fecha futura.

Enumeraciones reales: Currency DOP=1, USD=2. PaymentMethod Cash=1, BankTransfer=2, Card=3, Other=4. FinancialStatus Pending=1 (Pendiente), PartiallyPaid=2 (Parcialmente pagada), Paid=3 (Pagada), Voided=4 (Anulada). Estos estados financieros son distintos de ServiceStatus. Un vencimiento pasado con saldo no crea otro estado: se indica mediante isOverdue.

Ejemplo ilustrativo de abono; sustituir ID y token por los de una cuenta real de la API:

```json
{
  "amount": 25.50,
  "currency": 1,
  "paymentMethod": 2,
  "occurredAt": "2031-01-01T10:00:00-04:00",
  "description": "Cobro de prueba",
  "rowVersion": "TOKEN_DE_LA_CUENTA"
}
```

El token real es base64 de ocho bytes, generado por SQL Server. La aplicación lo trata como cadena opaca. Registrar o anular un abono modifica la versión de su cuenta, por lo que debe usarse la nueva respuesta antes del siguiente abono. No usar el token del servicio como token de cuenta o movimiento.

## Respuestas y filtros

FinancialPage: items, page, pageSize, totalCount. page 1..100000, pageSize 1..100 (defectos 1 y 20). Búsqueda literal parametrizada, hasta 254 caracteres. El conteo se aplica después de filtrar y antes de paginar. Lecturas no prometen una instantánea entre conteo y página.

MovementResponse: id, amount, currency, paymentMethod, occurredAt, description, directServiceId, accountId, resolvedServiceId, serviceCode, expenseCategoryId/expenseCategoryName nullable, isVoided, voidReason, voidedAt, voidedByUserId y rowVersion. directServiceId solo representa asociación directa; resolvedServiceId deriva también la asociación mediante cuenta. No sumar ambas rutas como movimientos diferentes.

Filtros de ingresos/gastos: page, pageSize, search (descripción o código de servicio), from inclusivo, to exclusivo, currency, paymentMethod, serviceId, isVoided, accountId. Gastos además categoryId. from/to exigen zona y, si se suministran ambos, from < to. isVoided omitido incluye vigentes y anulados; las sumas de cuentas siempre excluyen anulados. Orden: occurredAt descendente, createdAt descendente y id.

AccountResponse: id, counterparty (cliente o acreedor textual), description (código de servicio en cuenta por cobrar), transportServiceId, serviceCode, originalAmount, currency, totalPaid vigente, outstandingBalance = originalAmount - totalPaid, status, dueDate, isOverdue, isVoided, voidReason, voidedAt, voidedByUserId y rowVersion. En cuentas anuladas se conserva ese neto nominal para trazabilidad: **no representa una deuda exigible** y debe excluirse de totales pendientes. isOverdue siempre es false si está anulada o saldada. El día actual se calcula en America/Santo_Domingo; vence cuando dueDate es anterior a ese día, no durante el propio vencimiento.

Filtros de cuentas: page, pageSize, search (cliente/acreedor, descripción o código), currency, status, dueFrom y dueTo inclusivos, overdue boolean opcional y serviceId. dueFrom/dueTo excluyen cuentas sin vencimiento. Orden: createdAt descendente e id. Los estados se filtran sobre SUM SQL del libro completo, nunca sobre una página de movimientos.

FinancialWriteResponse contiene movement y account nullable. Movimiento independiente/directo: movement y account=null. Obligación/anulación de cuenta: account y movement=null. Cobro/pago o anulación de abono: **un solo** movement y su account actualizada. La respuesta se obtiene bajo la misma transacción antes de confirmar; no se fabrica un segundo ingreso/gasto.

## Autorización, errores y políticas

Administrator y Administrative consultan y registran con RecordFinancialMovements. Categorías usan ManageAdministration, ambos roles. Todas las anulaciones requieren VoidFinancialMovements/Administrator y también se valida ese privilegio en Application.

400 validation_failed/invalid_request: JSON, filtros, precisión, fechas, versión o campos no válidos. 401 http_401; 403 http_403/csrf_invalid/forbidden. 404 category_not_found, service_not_found, movement_not_found, account_not_found, financial_not_found. 409: inactive_category, cancelled_service, use_receivable, advance_requires_confirmation, currency_mismatch, overpayment, voided_account, active_movements, receivable_lifecycle, financial_integrity, financial_concurrency_conflict, financial_uniqueness_conflict. 503 database_unavailable para SQL, timeout o bloqueo; sin SQL ni trazas en la respuesta.

La anulación repetida de un registro ya anulado acepta un token sintácticamente válido y devuelve el estado existente sin nueva auditoría. Una versión obsoleta de un registro activo devuelve 409. Crear movimientos u obligaciones no ofrece idempotency key: ante resultado incierto, consultar antes de decidir un reintento. Los abonos exigen versión de cuenta, lo que además impide repetir con éxito un abono con el mismo token.

**Política de ingresos de servicios:** todos los cobros del precio van por la cuenta por cobrar. Un ingreso directo con servicio que ya tiene cuenta se rechaza con use_receivable. Pending sin cuenta se rechaza con advance_requires_confirmation; anticipos antes de confirmar y otros ingresos adicionales directos no tienen una clasificación inequívoca en el modelo actual y quedan pendientes de validación. No hay una excepción que permita registrar un cobro ambiguo sin reducir su saldo. Los ingresos independientes sí están disponibles. Gastos directos y obligaciones pueden asociarse a servicios existentes no cancelados, incluidos costos preparatorios Pending; su actividad bloquea la cancelación conservadora existente.

La anulación directa de una cuenta por cobrar activa se bloquea; su anulación normal ocurre al cancelar el servicio atómicamente según Fase 05A. No se anulan cuentas con movimientos vigentes. La cuenta por pagar puede anularse sin pagos vigentes; ello no crea gastos ni devoluciones. Reglas y límites: [finanzas](../finance/business-rules.md).
