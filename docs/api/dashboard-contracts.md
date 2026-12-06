# API del dashboard — Fase 07

Endpoint de solo lectura bajo `/api`, con JSON camelCase y enumeraciones numéricas. Usa la sesión por cookie HttpOnly de la Fase 03 y la política `ReadReports`, que tienen los roles Administrator y Administrative. Al ser GET, no necesita token CSRF. Todos los indicadores se calculan en SQL Server; el frontend solo los muestra.

## GET `/dashboard/summary`

| Parámetro | Tipo | Regla |
| --- | --- | --- |
| `from` | `AAAA-MM-DD` | Día de calendario de República Dominicana, inclusive. Si falta, se usa el primer día del mes actual. |
| `to` | `AAAA-MM-DD` | Inclusive. Si falta, se usa el último día del mes de `from` o del mes actual. |
| `currency` | `1` DOP, `2` USD | Opcional. Restringe los bloques financieros a una moneda. Sin él se devuelven ambas, siempre separadas. |

El período se convierte en el intervalo semiabierto `[from 00:00, to+1 00:00)` de America/Santo_Domingo, expresado en UTC. Se rechaza con 400 (`validation_failed`) un período invertido, uno anterior al año 2000 o uno de más de 1096 días.

### Respuesta `DashboardResponse`

| Campo | Contenido |
| --- | --- |
| `from`, `to`, `today` | Período aplicado y fecha actual en República Dominicana. |
| `granularity` | `1` diaria (períodos de hasta 62 días) o `2` mensual. |
| `generatedAt` | Instante del cálculo, ISO 8601 con zona. |
| `operations` | `periodServices`, `periodByStatus`, `currentByStatus`, `activeCustomers`, `activeDrivers`, `activeVehicles` y `upcomingLegs`. |
| `finance[]` | Una entrada por moneda: `income`, `expense`, `netCashFlow`, `receivableOutstanding`, `receivableOverdue`, `overdueReceivables`, `payableOutstanding`, `payableOverdue` y `overduePayables`. |
| `cashFlow[]` | Una serie por moneda con puntos `{ start, income, expense }`; se incluyen todos los días o meses del período, también los que valen cero. |
| `expensesByCategory[]` | `{ categoryId, categoryName, currency, amount }`, ordenado por moneda e importe. |
| `upcomingLegs[]` | Hasta 6 trayectos próximos: servicio, código, tipo, origen, destino, salida y estado. |
| `recentServices[]` | Hasta 6 servicios registrados más recientemente: código, cliente, tipo de viaje, estado, fecha programada, importe y moneda. |
| `recentMovements[]` | Hasta 8 movimientos vigentes por moneda: tipo (`1` ingreso, `2` gasto), importe, fecha, descripción, servicio, categoría y cuenta. |

`periodByStatus` y `currentByStatus` siempre contienen los cinco estados operativos, aunque alguno tenga conteo cero.

## Reglas de agregación

- **Servicios del período.** Se cuentan por la salida del trayecto de ida, que cada servicio tiene una sola vez (índice único servicio + tipo de trayecto). Así, un viaje de ida y vuelta suma 1.
- **Estados actuales.** Se cuentan sobre todos los servicios, sin filtro de período.
- **Próximos trayectos.** Trayectos con salida igual o posterior al instante actual, en estado Pending o Confirmed, de servicios no cancelados y que forman parte del itinerario vigente. El regreso retirado de un borrador que pasó a solo ida queda fuera, tanto por el itinerario como por su estado Cancelled.
- **Ingresos y gastos.** Suman solo los movimientos no anulados dentro del período. Un cobro o un pago es un único movimiento, así que no se cuenta dos veces.
- **Flujo neto.** Es ingresos menos gastos registrados. No equivale a utilidad contable.
- **Por cobrar y por pagar.** Muestran la situación actual, sin depender del período: importe original de las cuentas no anuladas menos sus cobros o pagos vigentes. El saldo vencido usa cuentas cuya `dueDate` es anterior a la fecha actual dominicana.
- **Monedas.** DOP y USD nunca se suman ni se convierten.
- **Series.** SQL agrupa por día dominicano (`OccurredAt` desplazado por el desfase de America/Santo_Domingo, que no aplica horario de verano). El resumen mensual se arma a partir de esas sumas diarias.

Un error de validación devuelve 400 con `code`. Sin sesión, 401. Si la base no responde, 503 (`database_unavailable`).
