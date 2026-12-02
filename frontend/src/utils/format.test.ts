import { describe, expect, it } from 'vitest'
import { formatDate, formatMoney, initials, PRESENTATION_TIME_ZONE } from './format'

describe('presentación dominicana', () => {
  it('distingue DOP de USD y conserva dos decimales sin convertir monedas', () => {
    expect(formatMoney(1234.5, 'DOP')).toContain('RD$')
    expect(formatMoney(1234.5, 'USD')).toContain('US$')
    expect(formatMoney(1234.5, 'DOP')).toContain('1,234.50')
    expect(formatMoney(1234.5, 'USD')).toContain('1,234.50')
    expect(formatMoney(Number.NaN, 'DOP')).toBe('—')
  })
  it('presenta instantes UTC en Santo Domingo, incluso al cambiar de día', () => {
    expect(PRESENTATION_TIME_ZONE).toBe('America/Santo_Domingo')
    expect(formatDate('2026-12-03T02:00:00Z')).toBe('2 de diciembre de 2026')
    expect(formatDate('2026-12-03T02:00:00Z', true)).toBe(formatDate('2026-12-02T22:00:00-04:00', true))
    expect(formatDate('invalid')).toBe('—')
  })
  it('calcula iniciales sin inventar nombres', () => {
    expect(initials('  Ana  Pérez ')).toBe('AP')
    expect(initials('')).toBe('U')
  })
})
