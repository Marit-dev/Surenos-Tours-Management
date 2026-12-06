import type { ServiceCurrency } from '../../types/transport'
import { localTime, validCalendarDate } from '../transport/model'

export const currencyCodes: Record<ServiceCurrency, 'DOP' | 'USD'> = { 1: 'DOP', 2: 'USD' }
export const movementLabels = { 1: 'Ingreso', 2: 'Gasto' } as const
export type PeriodPreset = 'month' | 'previous' | 'last30' | 'quarter' | 'year' | 'custom'
export const presetLabels: Record<PeriodPreset, string> = {
  month: 'Este mes', previous: 'Mes anterior', last30: 'Últimos 30 días', quarter: 'Últimos 3 meses', year: 'Este año', custom: 'Personalizado',
}
export interface Period { from: string; to: string }

const iso = (date: Date) => date.toISOString().slice(0, 10)
const utc = (value: string) => new Date(value + 'T00:00:00Z')
export function addDays(value: string, days: number) { const d = utc(value); d.setUTCDate(d.getUTCDate() + days); return iso(d) }
export function monthStart(value: string, offset = 0) { const d = utc(value); return iso(new Date(Date.UTC(d.getUTCFullYear(), d.getUTCMonth() + offset, 1))) }
export function monthEnd(value: string, offset = 0) { const d = utc(value); return iso(new Date(Date.UTC(d.getUTCFullYear(), d.getUTCMonth() + offset + 1, 0))) }

// Calendar day of República Dominicana, never the browser's own zone.
export function dominicanToday(now = new Date()) { return localTime(now.toISOString()).slice(0, 10) }

export function presetPeriod(preset: Exclude<PeriodPreset, 'custom'>, today: string): Period {
  switch (preset) {
    case 'month': return { from: monthStart(today), to: monthEnd(today) }
    case 'previous': return { from: monthStart(today, -1), to: monthEnd(today, -1) }
    case 'last30': return { from: addDays(today, -29), to: today }
    case 'quarter': return { from: monthStart(today, -2), to: monthEnd(today) }
    case 'year': return { from: today.slice(0, 4) + '-01-01', to: today.slice(0, 4) + '-12-31' }
  }
}

export function validRange(from: string, to: string) {
  if (!validCalendarDate(from) || !validCalendarDate(to) || from > to) return false
  return (utc(to).getTime() - utc(from).getTime()) / 86400000 + 1 <= 1096
}

export function calendarDay(value: string, month = false) {
  if (!validCalendarDate(value)) return '—'
  return new Intl.DateTimeFormat('es-DO', { timeZone: 'UTC', ...(month ? { month: 'short', year: 'numeric' } : { day: 'numeric', month: 'short' }) }).format(utc(value))
}

export function periodLabel(period: Period) {
  if (!validRange(period.from, period.to)) return 'Período no válido'
  const long = new Intl.DateTimeFormat('es-DO', { timeZone: 'UTC', day: 'numeric', month: 'long', year: 'numeric' })
  return period.from === period.to ? long.format(utc(period.from)) : long.formatRange(utc(period.from), utc(period.to))
}

export function compactMoney(amount: number, currency: ServiceCurrency) {
  return new Intl.NumberFormat('es-DO', { style: 'currency', currency: currencyCodes[currency], notation: 'compact', maximumFractionDigits: 1 }).format(amount)
}

// Round axis maximum: 1, 2, 2.5 or 5 times a power of ten, never below the data.
export function niceMax(value: number) {
  if (!(value > 0)) return 1
  const power = 10 ** Math.floor(Math.log10(value))
  return ([1, 2, 2.5, 5, 10].map((step) => step * power).find((candidate) => candidate >= value) ?? 10 * power)
}

export function greetingName(displayName: string) {
  const first = displayName.trim().split(/\s+/)[0] ?? ''
  return first ? first.charAt(0).toLocaleUpperCase('es-DO') + first.slice(1) : ''
}
export function greeting(now = new Date()) {
  const hour = Number(localTime(now.toISOString()).slice(11, 13))
  return hour < 12 ? 'Buenos días' : hour < 19 ? 'Buenas tardes' : 'Buenas noches'
}

// Validated categorical pair (light surface): chroma, CVD separation and 3:1 contrast pass.
export const seriesColors = { income: '#00968c', expense: '#b97d00' } as const
export const PAGE_SIZE = 20
export const reportTabs = [
  { to: '/reportes/servicios', label: 'Servicios', icon: 'calendar' },
  { to: '/reportes/flujo-de-efectivo', label: 'Flujo de efectivo', icon: 'moneyIn' },
  { to: '/reportes/cuentas-por-cobrar', label: 'Cuentas por cobrar', icon: 'wallet' },
  { to: '/reportes/cuentas-por-pagar', label: 'Cuentas por pagar', icon: 'wallet' },
] as const

export function shortDate(instant: string, withTime = true) {
  const date = new Date(instant)
  if (Number.isNaN(date.getTime())) return '—'
  return new Intl.DateTimeFormat('es-DO', { timeZone: 'America/Santo_Domingo', dateStyle: 'medium', ...(withTime ? { timeStyle: 'short' as const } : {}) }).format(date)
}
