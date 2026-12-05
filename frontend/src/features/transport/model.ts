import type { Availability, Leg, LegInput, OperationalStatus, ServiceCurrency, ServiceInput, ServiceQuery, TransportService, TripType } from '../../types/transport'
import { PRESENTATION_TIME_ZONE, formatMoney } from '../../utils/format'

export const statusLabels: Record<OperationalStatus, string> = { 1: 'Pendiente', 2: 'Confirmado', 3: 'En proceso', 4: 'Completado', 5: 'Cancelado' }
export const tripLabels: Record<TripType, string> = { 1: 'Solo ida', 2: 'Ida y vuelta' }
export const currencyLabels: Record<ServiceCurrency, string> = { 1: 'Pesos dominicanos (DOP)', 2: 'Dólares estadounidenses (USD)' }
export const serviceMoney = (amount: number, currency: ServiceCurrency) => formatMoney(amount, currency === 1 ? 'DOP' : 'USD')
const pad = (value: number) => String(value).padStart(2, '0')
const formatter = new Intl.DateTimeFormat('en-CA', { timeZone: PRESENTATION_TIME_ZONE, year: 'numeric', month: '2-digit', day: '2-digit', hour: '2-digit', minute: '2-digit', second: '2-digit', hourCycle: 'h23' })
export function localTime(instant: string) {
  const value = new Date(instant)
  if (!Number.isFinite(value.getTime())) return ''
  const parts = Object.fromEntries(formatter.formatToParts(value).map((part) => [part.type, part.value]))
  return `${parts.year}-${parts.month}-${parts.day}T${parts.hour}:${parts.minute}:${parts.second}`
}
// Wall-clock conversion through the explicit IANA zone. Never parse a zone-less string with new Date().
export function toInstant(input: string): string | null {
  const match = /^(\d{4})-(\d{2})-(\d{2})T(\d{2}):(\d{2})(?::(\d{2}))?$/.exec(input)
  if (!match) return null
  const [year, month, day, hour, minute, second] = match.slice(1).map((value) => Number(value || 0))
  if (!year || year < 1900 || year > 9999 || !month || !day || hour === undefined || minute === undefined || second === undefined) return null
  const wall = Date.UTC(year, month - 1, day, hour, minute, second)
  const normalized = `${year}-${pad(month)}-${pad(day)}T${pad(hour)}:${pad(minute)}:${pad(second)}`
  if (new Date(wall).toISOString().slice(0, 19) !== normalized) return null
  let guess = wall
  for (let i = 0; i < 4; i++) {
    const projected = localTime(new Date(guess).toISOString())
    const projectedWall = Date.parse(projected + 'Z')
    if (!Number.isFinite(projectedWall)) return null
    const difference = wall - projectedWall
    guess += difference
    if (!difference) break
  }
  const result = new Date(guess).toISOString()
  return localTime(result) === normalized ? result : null
}
export function validCalendarDate(value: string) { return /^\d{4}-\d{2}-\d{2}$/.test(value) && toInstant(value + 'T00:00:00') !== null }
export function dateBoundary(value: string, nextDay = false): string | undefined {
  if (!validCalendarDate(value)) return undefined
  const day = nextDay ? new Date(Date.parse(value + 'T00:00:00Z') + 86400000).toISOString().slice(0, 10) : value
  return toInstant(day + 'T00:00:00') ?? undefined
}
export function moneyCents(text: string): bigint | null {
  if (!/^\d+(?:\.\d{1,2})?$/.test(text.trim())) return null
  const [whole = '0', decimals = ''] = text.trim().split('.')
  const cents = BigInt(whole) * 100n + BigInt(decimals.padEnd(2, '0'))
  return cents > 0n && cents <= 999999999999999999n ? cents : null
}
export function moneyNumber(text: string): number | null {
  const cents = moneyCents(text)
  const number = Number(text)
  return cents !== null && moneyCents(String(number)) === cents ? number : null
}
export interface LegValues { origin: string; destination: string; departure: string; arrival: string; driverId: string; vehicleId: string; driverLabel: string; vehicleLabel: string; original?: Leg }
export interface ServiceValues { customerId: string; customerName: string; tripType: TripType; passengers: string; amount: string; currency: ServiceCurrency; outbound: LegValues; return: LegValues }
const emptyLeg = (): LegValues => ({ origin: '', destination: '', departure: '', arrival: '', driverId: '', vehicleId: '', driverLabel: '', vehicleLabel: '' })
function legValues(leg?: Leg): LegValues { return leg ? { origin: leg.origin, destination: leg.destination, departure: localTime(leg.departureAt), arrival: localTime(leg.arrivalAt), driverId: leg.driverId ?? '', vehicleId: leg.vehicleId ?? '', driverLabel: leg.driverName ?? '', vehicleLabel: leg.licensePlate ?? '', original: leg } : emptyLeg() }
export function serviceValues(service?: TransportService): ServiceValues {
  return { customerId: service?.customerId ?? '', customerName: service?.customerName ?? '', tripType: service?.tripType ?? 1, passengers: service ? String(service.passengerCount) : '', amount: service ? String(service.agreedAmount) : '', currency: service?.currency ?? 1, outbound: legValues(service?.legs.find((leg) => leg.legType === 1)), return: legValues(service?.legs.find((leg) => leg.legType === 2)) }
}
export type FormErrors = Record<string, string>
export function validateService(values: ServiceValues): FormErrors {
  const errors: FormErrors = {}
  if (!values.customerId) errors.customerId = 'Selecciona un cliente activo.'
  if (!/^\d+$/.test(values.passengers) || Number(values.passengers) < 1 || Number(values.passengers) > 2147483647) errors.passengers = 'Escribe una cantidad entera entre 1 y 2147483647.'
  if (moneyNumber(values.amount) === null) errors.amount = 'Escribe un precio positivo, con hasta dos decimales y precisión válida. Usa punto decimal.'
  if (![1, 2].includes(values.currency)) errors.currency = 'Selecciona DOP o USD.'
  if (![1, 2].includes(values.tripType)) errors.tripType = 'Selecciona un tipo de viaje.'
  for (const name of values.tripType === 2 ? ['outbound', 'return'] as const : ['outbound'] as const) {
    const leg = values[name]
    for (const field of ['origin', 'destination'] as const) if (!leg[field].trim() || leg[field].trim().length > 200) errors[`${name}.${field}`] = 'Escribe un lugar de hasta 200 caracteres.'
    const departure = toInstant(leg.departure), arrival = toInstant(leg.arrival)
    if (!departure) errors[`${name}.departure`] = 'Indica fecha y hora válidas de salida.'
    if (!arrival) errors[`${name}.arrival`] = 'Indica fecha y hora válidas de llegada.'
    if (departure && arrival && arrival <= departure) errors[`${name}.arrival`] = 'La llegada debe ser posterior a la salida.'
  }
  const arrival = toInstant(values.outbound.arrival), back = toInstant(values.return.departure)
  if (values.tripType === 2 && arrival && back && back < arrival) errors['return.departure'] = 'El regreso no puede salir antes de terminar la ida.'
  return errors
}
function legPayload(value: LegValues, legType: 1 | 2): LegInput {
  return { legType, origin: value.origin.trim(), destination: value.destination.trim(), departureAt: value.original && localTime(value.original.departureAt) === value.departure ? value.original.departureAt : toInstant(value.departure)!, arrivalAt: value.original && localTime(value.original.arrivalAt) === value.arrival ? value.original.arrivalAt : toInstant(value.arrival)!, driverId: value.driverId || null, vehicleId: value.vehicleId || null }
}
export function servicePayload(values: ServiceValues, rowVersion?: string): ServiceInput {
  if (Object.keys(validateService(values)).length) throw new Error('Formulario no válido.')
  return { customerId: values.customerId, tripType: values.tripType, passengerCount: Number(values.passengers), agreedAmount: moneyNumber(values.amount)!, currency: values.currency, legs: values.tripType === 2 ? [legPayload(values.outbound, 1), legPayload(values.return, 2)] : [legPayload(values.outbound, 1)], ...(rowVersion ? { rowVersion } : {}) }
}
export function resourceIssues(leg: LegValues, data: Availability | null) {
  return { driver: !!leg.driverId && !!data && !data.drivers.some((item) => item.id === leg.driverId), vehicle: !!leg.vehicleId && !!data && !data.vehicles.some((item) => item.id === leg.vehicleId) }
}
export function canCancel(service: TransportService, administrator: boolean) { return service.availableActions.includes('cancel') && (service.status === 1 || service.status === 2 && administrator) }
export function canStart(service: TransportService, leg: Leg) { return service.availableActions.includes('start') && leg.status === 2 && (service.status === 2 || service.status === 3) && (leg.legType === 1 || service.legs.find((item) => item.legType === 1)?.status === 4) }
export function canComplete(service: TransportService, leg: Leg) { return service.availableActions.includes('complete') && service.status === 3 && leg.status === 3 }
export function listQuery(parameters: URLSearchParams): ServiceQuery {
  const page = Number(parameters.get('pagina') || 1)
  const status = Number(parameters.get('estado')), trip = Number(parameters.get('tipo')), currency = Number(parameters.get('moneda'))
  return { page: Number.isInteger(page) && page > 0 && page <= 100000 ? page : 1, pageSize: 10, search: parameters.get('buscar') ?? '', ...([1, 2, 3, 4, 5].includes(status) ? { status: status as OperationalStatus } : {}), ...([1, 2].includes(trip) ? { tripType: trip as TripType } : {}), ...([1, 2].includes(currency) ? { currency: currency as ServiceCurrency } : {}), ...(parameters.get('cliente') ? { customerId: parameters.get('cliente')! } : {}), ...(parameters.get('desde') ? { from: dateBoundary(parameters.get('desde')!) } : {}), ...(parameters.get('hasta') ? { to: dateBoundary(parameters.get('hasta')!, true) } : {}) }
}
export function filterParameters(parameters: URLSearchParams, name: string, value: string) { const next = new URLSearchParams(parameters); if (value) next.set(name, value); else next.delete(name); next.set('pagina', '1'); return next }
export function servicesReturn(value: unknown) { if (typeof value !== 'string') return '/servicios'; try { const url = new URL(value, 'http://local'); return url.origin === 'http://local' && url.pathname === '/servicios' ? url.pathname + url.search : '/servicios' } catch { return '/servicios' } }
