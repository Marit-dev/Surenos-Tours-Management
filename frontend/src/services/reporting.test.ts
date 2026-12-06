import { afterEach, describe, expect, it, vi } from 'vitest'
import { api } from './api'
import { reportingApi, reportSearch } from './reporting'

afterEach(() => vi.restoreAllMocks())
describe('contratos HTTP de dashboard y reportes', () => {
  it('consulta los cinco endpoints de lectura con parámetros codificados y sin escrituras', async () => {
    const spy = vi.spyOn(api, 'request').mockResolvedValue({}), signal = new AbortController().signal
    await reportingApi.dashboard({ from: '2031-03-01', to: '2031-03-31' }, signal)
    expect(spy).toHaveBeenLastCalledWith('/dashboard/summary?from=2031-03-01&to=2031-03-31', { signal })
    await reportingApi.dashboard({})
    expect(spy).toHaveBeenLastCalledWith('/dashboard/summary', {})
    await reportingApi.services({ page: 2, pageSize: 20, search: 'Ana & [%]', status: 5, currency: 1, from: '2031-03-01', to: '2031-03-31' }, signal)
    expect(spy).toHaveBeenLastCalledWith('/reports/services?page=2&pageSize=20&search=Ana+%26+%5B%25%5D&status=5&currency=1&from=2031-03-01&to=2031-03-31', { signal })
    await reportingApi.cashFlow({ currency: 2, page: 1, pageSize: 20, type: 1 }, signal)
    expect(spy).toHaveBeenLastCalledWith('/reports/cash-flow?currency=2&page=1&pageSize=20&type=1', { signal })
    await reportingApi.accounts('receivables', { page: 1, pageSize: 20, overdue: false }, signal)
    expect(spy).toHaveBeenLastCalledWith('/reports/accounts-receivable?page=1&pageSize=20&overdue=false', { signal })
    await reportingApi.accounts('payables', { page: 1, pageSize: 20, status: 4, dueFrom: '2031-01-01' }, signal)
    expect(spy).toHaveBeenLastCalledWith('/reports/accounts-payable?page=1&pageSize=20&status=4&dueFrom=2031-01-01', { signal })
    expect(spy.mock.calls.every(([, options]) => !(options && 'method' in options))).toBe(true)
  })
  it('omite filtros vacíos o indefinidos', () => {
    expect(reportSearch({ page: 1, search: '', currency: undefined, overdue: false })).toBe('page=1&overdue=false')
  })
})
