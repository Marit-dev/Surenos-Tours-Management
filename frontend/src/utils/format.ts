export const PRESENTATION_TIME_ZONE = 'America/Santo_Domingo'
export type Currency = 'DOP' | 'USD'

export function formatMoney(amount: number, currency: Currency) {
  if (currency !== 'DOP' && currency !== 'USD') throw new RangeError('Moneda no admitida.')
  if (!Number.isFinite(amount)) return '—'
  return new Intl.NumberFormat('es-DO', { style: 'currency', currency, minimumFractionDigits: 2, maximumFractionDigits: 2 }).format(amount)
}

export function formatDate(value: Date | string, withTime = false) {
  const date = value instanceof Date ? value : new Date(value)
  if (Number.isNaN(date.getTime())) return '—'
  return new Intl.DateTimeFormat('es-DO', {
    timeZone: PRESENTATION_TIME_ZONE,
    dateStyle: 'long',
    ...(withTime ? { timeStyle: 'short' as const } : {}),
  }).format(date)
}

export function initials(name: string) {
  return name.trim().split(/\s+/).slice(0, 2).map((word) => word[0] ?? '').join('').toLocaleUpperCase('es-DO') || 'U'
}
