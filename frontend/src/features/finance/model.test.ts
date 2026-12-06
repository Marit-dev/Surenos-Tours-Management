import { afterEach, describe, expect, it, vi } from 'vitest'
import type { FinancialAccount } from '../../types/finance'
import { accountQuery, apiCents, calendarLabel, canSettle, canVoidAccount, centsText, changeFilter, emptyMoney, estimateBalance, financialLabels, movementBody, movementQuery, paymentLabels, safeAccount, safeFinanceReturn, validateMoney, validPeriod } from './model'

const account: FinancialAccount = { id: 'account', counterparty: 'Cliente de prueba', description: 'Prueba', transportServiceId: 'service', serviceCode: 'SRV-TEST', originalAmount: 100, currency: 2, totalPaid: 40, outstandingBalance: 60, status: 2, dueDate: '2031-01-10', isOverdue: false, isVoided: false, voidReason: null, voidedAt: null, voidedByUserId: null, rowVersion: 'opaque-account' }
afterEach(() => vi.unstubAllEnvs())
describe('modelo financiero de presentación', () => {
  it('traduce enumeraciones reales y no confunde los estados operativos', () => { expect(paymentLabels).toEqual({ 1: 'Efectivo', 2: 'Transferencia bancaria', 3: 'Tarjeta', 4: 'Otro' }); expect(financialLabels[3]).toBe('Pagada'); expect(financialLabels[4]).toBe('Anulada') })
  it.each(['UTC', 'Pacific/Honolulu', 'Asia/Tokyo'])('envía Santo Domingo explícito y conserva DateOnly en %s', (zone) => {
    vi.stubEnv('TZ', zone); const values = { ...emptyMoney(), amount: '10.50', occurredAt: '2031-01-01T10:00', description: ' Prueba ' }
    expect(movementBody(values)).toEqual({ amount: 10.5, currency: 1, paymentMethod: 1, occurredAt: '2031-01-01T14:00:00.000Z', description: 'Prueba' }); expect(calendarLabel('2031-01-10')).toContain('10 de enero')
  })
  it.each(['0', '-1', '1.001', '1,25', '10000000000000000', '90071992547409.91'])('rechaza importes no válidos o de conversión insegura %s', (amount) => expect(validateMoney({ ...emptyMoney(), amount }, 'incomes')).toHaveProperty('amount'))
  it('estima con centavos sin convertir monedas y no altera el saldo oficial', () => { expect(estimateBalance(account, '0.10')).toBe(59.9); expect(estimateBalance(account, '60.00')).toBe(0); expect(estimateBalance(account, '60.01')).toBeNull(); expect(account.outstandingBalance).toBe(60); expect(centsText(1n)).toBe('0.01'); expect(apiCents(0)).toBe(0n) })
  it('bloquea abonos de cuentas anuladas, pagadas o de lectura monetaria insegura', () => {
    expect(canSettle(account)).toBe(true); expect(canSettle({ ...account, isVoided: true })).toBe(false); expect(canSettle({ ...account, status: 3, outstandingBalance: 0 })).toBe(false)
    expect(safeAccount({ ...account, originalAmount: 1e16 })).toBe(false); expect(apiCents(Number.NaN)).toBeNull()
  })
  it('conserva permisos y ciclo de vida de anulaciones de cuentas', () => {
    const pending = { ...account, totalPaid: 0 }
    expect(canVoidAccount(pending, false, 'payables')).toBe(false); expect(canVoidAccount(account, true, 'payables')).toBe(false); expect(canVoidAccount(pending, true, 'payables')).toBe(true)
    expect(canVoidAccount(pending, true, 'receivables', 2)).toBe(false); expect(canVoidAccount(pending, true, 'receivables', 4)).toBe(false); expect(canVoidAccount(pending, true, 'receivables', 5)).toBe(true)
  })
  it('valida categorías, descripción, acreedor, fecha y saldo sin aceptar campos derivados', () => {
    const values = { ...emptyMoney(), amount: '20', occurredAt: '2031-01-01T10:00', description: 'Prueba' }
    expect(validateMoney(values, 'incomes', account)).toEqual({}); expect(validateMoney(values, 'expenses')).toHaveProperty('categoryId'); expect(validateMoney({ ...values, description: ' ' }, 'incomes')).toHaveProperty('description')
    expect(validateMoney({ ...values, dueDate: '2031-02-30' }, 'payable')).toHaveProperty('dueDate'); expect(validateMoney(values, 'payable')).toHaveProperty('creditorName'); expect(movementBody(values)).not.toHaveProperty('balance')
  })
  it('construye filtros SQL con día final inclusivo y reinicia página', () => {
    const p = new URLSearchParams('pagina=2&buscar=prueba&moneda=2&metodo=3&estado=anulados&desde=2031-01-01&hasta=2031-01-02&cuenta=a')
    expect(movementQuery(p)).toMatchObject({ page: 2, currency: 2, paymentMethod: 3, isVoided: true, from: '2031-01-01T04:00:00.000Z', to: '2031-01-03T04:00:00.000Z', accountId: 'a' })
    expect(movementQuery(changeFilter(p, 'buscar', 'otro')).page).toBe(1); expect(validPeriod(new URLSearchParams('desde=2031-02-02&hasta=2031-01-01'))).toBe(false)
    expect(accountQuery(new URLSearchParams('desde=2031-01-01&hasta=2031-01-02&estado=4&vencidas=no'))).toMatchObject({ dueFrom: '2031-01-01', dueTo: '2031-01-02', status: 4, overdue: false })
    expect(safeFinanceReturn('//external.test', '/ingresos')).toBe('/ingresos'); expect(safeFinanceReturn('/ingresos?pagina=2', '/ingresos')).toBe('/ingresos?pagina=2')
  })
})
