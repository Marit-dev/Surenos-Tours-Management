import { describe, expect, it } from 'vitest'
import { addDays, calendarDay, dominicanToday, greeting, greetingName, monthEnd, monthStart, niceMax, periodLabel, presetPeriod, validRange } from './model'

describe('períodos y formatos de reportes', () => {
  it('usa el día calendario de República Dominicana, no el del navegador', () => {
    expect(dominicanToday(new Date('2031-04-01T03:30:00Z'))).toBe('2031-03-31')
    expect(dominicanToday(new Date('2031-04-01T04:00:00Z'))).toBe('2031-04-01')
  })
  it('calcula los períodos predefinidos con meses de longitud real', () => {
    expect(presetPeriod('month', '2032-02-10')).toEqual({ from: '2032-02-01', to: '2032-02-29' })
    expect(presetPeriod('previous', '2031-01-15')).toEqual({ from: '2030-12-01', to: '2030-12-31' })
    expect(presetPeriod('last30', '2031-03-30')).toEqual({ from: '2031-03-01', to: '2031-03-30' })
    expect(presetPeriod('quarter', '2031-03-05')).toEqual({ from: '2031-01-01', to: '2031-03-31' })
    expect(presetPeriod('year', '2031-07-04')).toEqual({ from: '2031-01-01', to: '2031-12-31' })
    expect([monthStart('2031-03-31', 1), monthEnd('2031-01-31', 1), addDays('2031-12-31', 1)]).toEqual(['2031-04-01', '2031-02-28', '2032-01-01'])
  })
  it('valida orden, fechas reales y un máximo de 1096 días', () => {
    expect(validRange('2031-03-01', '2031-03-01')).toBe(true)
    expect(validRange('2031-03-02', '2031-03-01')).toBe(false)
    expect(validRange('2031-02-30', '2031-03-01')).toBe(false)
    expect(validRange('2028-01-01', '2030-12-31')).toBe(true)
    expect(validRange('2028-01-01', '2031-01-01')).toBe(false)
    expect(periodLabel({ from: '2031-03-02', to: '2031-03-01' })).toBe('Período no válido')
  })
  it('formatea ejes, saludo y nombre sin depender de la zona del navegador', () => {
    expect(niceMax(0)).toBe(1); expect(niceMax(730)).toBe(1000); expect(niceMax(180)).toBe(200); expect(niceMax(2400)).toBe(2500)
    expect(calendarDay('2031-03-01')).toMatch(/1/); expect(calendarDay('fecha')).toBe('—')
    expect(greetingName('  ana maría  ')).toBe('Ana'); expect(greetingName(' ')).toBe('')
    expect(greeting(new Date('2031-03-01T13:00:00Z'))).toBe('Buenos días')
    expect(greeting(new Date('2031-03-01T20:00:00Z'))).toBe('Buenas tardes')
    expect(greeting(new Date('2031-03-02T01:00:00Z'))).toBe('Buenas noches')
  })
})
