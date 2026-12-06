import type { IconName } from '../../components/Icon'
import type { AccountKind, AccountQuery, FinancialAccount, FinancialStatus, MovementKind, MovementQuery, PaymentMethod } from '../../types/finance'
import type { ServiceCurrency } from '../../types/transport'
import { dateBoundary, moneyCents, moneyNumber, toInstant, validCalendarDate } from '../transport/model'

export { localTime, moneyNumber, serviceMoney as financeMoney, validCalendarDate } from '../transport/model'
export const paymentLabels: Record<PaymentMethod, string> = { 1: 'Efectivo', 2: 'Transferencia bancaria', 3: 'Tarjeta', 4: 'Otro' }
export const financialLabels: Record<FinancialStatus, string> = { 1: 'Pendiente', 2: 'Parcialmente pagada', 3: 'Pagada', 4: 'Anulada' }
export const financeDefinitions = {
  incomes: { base: '/ingresos', title: 'Ingresos', singular: 'ingreso', create: 'Nuevo ingreso', icon: 'moneyIn' as IconName, description: 'Consulta las entradas de dinero y los cobros registrados.' },
  expenses: { base: '/gastos', title: 'Gastos', singular: 'gasto', create: 'Nuevo gasto', icon: 'moneyOut' as IconName, description: 'Controla los desembolsos y su clasificación.' },
  receivables: { base: '/cuentas-por-cobrar', title: 'Cuentas por cobrar', singular: 'cuenta por cobrar', icon: 'wallet' as IconName, description: 'Consulta las obligaciones de clientes y registra sus cobros.' },
  payables: { base: '/cuentas-por-pagar', title: 'Cuentas por pagar', singular: 'cuenta por pagar', create: 'Nueva obligación', icon: 'wallet' as IconName, description: 'Gestiona obligaciones y pagos de la empresa.' },
  categories: { base: '/categorias-gastos', title: 'Categorías de gastos', singular: 'categoría', create: 'Nueva categoría', icon: 'folder' as IconName, description: 'Organiza los gastos y conserva su historial.' },
} as const
export function relatedAccount(kind: MovementKind): AccountKind { return kind === 'incomes' ? 'receivables' : 'payables' }
export function safeFinanceReturn(value: unknown, base: string) {
  if (typeof value !== 'string') return base
  try { const url = new URL(value, 'http://local'); return url.origin === 'http://local' && url.pathname === base ? url.pathname + url.search : base } catch { return base }
}
export function calendarLabel(value: string | null) {
  if (!value || !validCalendarDate(value)) return 'Sin vencimiento'
  return new Intl.DateTimeFormat('es-DO', { timeZone: 'UTC', dateStyle: 'long' }).format(new Date(value + 'T00:00:00Z'))
}
export function apiCents(amount: number): bigint | null {
  if (!Number.isFinite(amount) || amount < 0) return null
  const cents = amount === 0 ? 0n : moneyCents(String(amount))
  return cents !== null && cents <= BigInt(Number.MAX_SAFE_INTEGER) ? cents : null
}
export function centsText(cents: bigint) { return `${cents / 100n}.${String(cents % 100n).padStart(2, '0')}` }
export function safeAccount(account: FinancialAccount) { return [account.originalAmount, account.totalPaid, account.outstandingBalance].every((n) => apiCents(n) !== null) }
export function canSettle(account: FinancialAccount) { return !account.isVoided && (account.status === 1 || account.status === 2) && account.outstandingBalance > 0 && safeAccount(account) }
export function canVoidAccount(account: FinancialAccount, administrator: boolean, kind: AccountKind, serviceStatus?: number) {
  return administrator && !account.isVoided && account.status !== 4 && account.totalPaid === 0 && (kind === 'payables' || serviceStatus === 5)
}
export function estimateBalance(account: FinancialAccount, text: string) {
  const balance = apiCents(account.outstandingBalance), amount = moneyCents(text)
  return balance !== null && amount !== null && amount <= balance ? Number(centsText(balance - amount)) : null
}
export interface MoneyValues { amount: string; currency: ServiceCurrency; paymentMethod: PaymentMethod; occurredAt: string; description: string; categoryId: string; categoryName: string; serviceId: string; serviceName: string; creditorName: string; dueDate: string }
export function emptyMoney(): MoneyValues { return { amount: '', currency: 1, paymentMethod: 1, occurredAt: '', description: '', categoryId: '', categoryName: '', serviceId: '', serviceName: '', creditorName: '', dueDate: '' } }
export function validateMoney(values: MoneyValues, kind: MovementKind | 'payable', account?: FinancialAccount): Record<string, string> {
  const errors: Record<string, string> = {}
  if (moneyNumber(values.amount) === null) errors.amount = 'Indica un importe positivo con hasta dos decimales y precisión válida.'
  if (!values.description.trim() || values.description.trim().length > 500) errors.description = 'Descripción obligatoria de hasta 500 caracteres.'
  if (![1, 2].includes(values.currency)) errors.currency = 'Selecciona DOP o USD.'
  if (kind === 'payable') {
    if (!values.creditorName.trim() || values.creditorName.trim().length > 200) errors.creditorName = 'Acreedor obligatorio de hasta 200 caracteres.'
    if (values.dueDate && !validCalendarDate(values.dueDate)) errors.dueDate = 'Indica un vencimiento válido.'
  } else {
    if (!toInstant(values.occurredAt)) errors.occurredAt = 'Indica fecha y hora válidas de República Dominicana.'
    if (![1, 2, 3, 4].includes(values.paymentMethod)) errors.paymentMethod = 'Selecciona un método de pago.'
    if (kind === 'expenses' && !values.categoryId) errors.categoryId = 'Selecciona una categoría activa.'
  }
  if (account) {
    if (!canSettle(account)) errors.amount = 'La cuenta no admite abonos desde esta interfaz.'
    else if (estimateBalance(account, values.amount) === null) errors.amount = 'El importe debe ser positivo y no superar el saldo conocido.'
  }
  return errors
}
export function movementBody(values: MoneyValues, currency = values.currency) {
  return { amount: moneyNumber(values.amount)!, currency, paymentMethod: values.paymentMethod, occurredAt: toInstant(values.occurredAt)!, description: values.description.trim() }
}
export function financePage(params: URLSearchParams) { const n = Number(params.get('pagina') || 1); return Number.isInteger(n) && n >= 1 && n <= 100000 ? n : 1 }
export function changeFilter(params: URLSearchParams, key: string, value: string) { const next = new URLSearchParams(params); if (value) next.set(key, value); else next.delete(key); next.set('pagina', '1'); return next }
const currencyFilter = (p: URLSearchParams) => p.get('moneda') === '1' || p.get('moneda') === '2' ? Number(p.get('moneda')) as ServiceCurrency : undefined
export function validPeriod(p: URLSearchParams, calendar = false) {
  const from = p.get('desde') ?? '', to = p.get('hasta') ?? ''
  return (!from || validCalendarDate(from)) && (!to || (calendar ? validCalendarDate(to) : !!dateBoundary(to, true))) && (!from || !to || from <= to)
}
export function movementQuery(p: URLSearchParams): MovementQuery {
  const method = Number(p.get('metodo'))
  return { page: financePage(p), pageSize: 10, search: p.get('buscar') ?? '', currency: currencyFilter(p),
    ...(method >= 1 && method <= 4 ? { paymentMethod: method as PaymentMethod } : {}),
    ...(p.get('estado') === 'vigentes' ? { isVoided: false } : p.get('estado') === 'anulados' ? { isVoided: true } : {}),
    ...(p.get('desde') ? { from: dateBoundary(p.get('desde')!) } : {}), ...(p.get('hasta') ? { to: dateBoundary(p.get('hasta')!, true) } : {}),
    ...(p.get('servicio') ? { serviceId: p.get('servicio')! } : {}), ...(p.get('categoria') ? { categoryId: p.get('categoria')! } : {}), ...(p.get('cuenta') ? { accountId: p.get('cuenta')! } : {}) }
}
export function accountQuery(p: URLSearchParams): AccountQuery {
  const status = Number(p.get('estado'))
  return { page: financePage(p), pageSize: 10, search: p.get('buscar') ?? '', currency: currencyFilter(p),
    ...(status >= 1 && status <= 4 ? { status: status as FinancialStatus } : {}), ...(p.get('desde') ? { dueFrom: p.get('desde')! } : {}), ...(p.get('hasta') ? { dueTo: p.get('hasta')! } : {}),
    ...(p.get('vencidas') === 'si' ? { overdue: true } : p.get('vencidas') === 'no' ? { overdue: false } : {}), ...(p.get('servicio') ? { serviceId: p.get('servicio')! } : {}) }
}
