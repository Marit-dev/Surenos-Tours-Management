import { afterEach, describe, expect, it, vi } from 'vitest'
import { api, createApiClient } from './api'
import { financeApi, financeSearch } from './finance'

afterEach(() => vi.restoreAllMocks())
describe('contratos HTTP financieros', () => {
  it('integra los 22 endpoints reales sin duplicar cobros ni pagos', async () => {
    const spy = vi.spyOn(api, 'request').mockResolvedValue({}), signal = new AbortController().signal
    await financeApi.categories({ page: 2, pageSize: 10, search: '[%]', isActive: false }, signal)
    expect(spy).toHaveBeenLastCalledWith('/expense-categories?page=2&pageSize=10&search=%5B%25%5D&isActive=false', { signal })
    await financeApi.category('id/encoded', signal); expect(spy).toHaveBeenLastCalledWith('/expense-categories/id%2Fencoded', { signal })
    await financeApi.createCategory('Prueba'); expect(spy).toHaveBeenLastCalledWith('/expense-categories', { method: 'POST', body: { name: 'Prueba' } })
    await financeApi.updateCategory('id', 'Otra'); expect(spy).toHaveBeenLastCalledWith('/expense-categories/id', { method: 'PUT', body: { name: 'Otra' } })
    await financeApi.categoryStatus('id', false); expect(spy).toHaveBeenLastCalledWith('/expense-categories/id/status', { method: 'PATCH', body: { isActive: false } })
    const version = { rowVersion: 'opaque', reason: 'Prueba' }, body = { amount: 25.5, currency: 1 as const, paymentMethod: 2 as const, occurredAt: '2031-01-01T14:00:00Z', description: 'Prueba' }
    for (const kind of ['incomes', 'expenses'] as const) {
      await financeApi.movements(kind, { page: 1, pageSize: 10, accountId: 'account' }, signal); expect(spy).toHaveBeenLastCalledWith('/' + kind + '?page=1&pageSize=10&accountId=account', { signal })
      await financeApi.movement(kind, 'id', signal); expect(spy).toHaveBeenLastCalledWith('/' + kind + '/id', { signal })
      if (kind === 'incomes') await financeApi.createIncome(body); else await financeApi.createExpense({ ...body, expenseCategoryId: 'category', transportServiceId: null })
      expect(spy).toHaveBeenLastCalledWith('/' + kind, expect.objectContaining({ method: 'POST' }))
      await financeApi.voidMovement(kind, 'id', version); expect(spy).toHaveBeenLastCalledWith('/' + kind + '/id/void', { method: 'POST', body: version })
    }
    for (const kind of ['receivables', 'payables'] as const) {
      const path = kind === 'receivables' ? '/accounts-receivable' : '/accounts-payable'
      await financeApi.accounts(kind, { page: 1, pageSize: 10, overdue: false }, signal); expect(spy).toHaveBeenLastCalledWith(path + '?page=1&pageSize=10&overdue=false', { signal })
      await financeApi.account(kind, 'id', signal); expect(spy).toHaveBeenLastCalledWith(path + '/id', { signal })
      await financeApi.voidAccount(kind, 'id', version); expect(spy).toHaveBeenLastCalledWith(path + '/id/void', { method: 'POST', body: version })
    }
    await financeApi.createPayable({ creditorName: 'Prueba', description: 'Prueba', amount: 100, currency: 2, dueDate: '2031-01-10', transportServiceId: null }); expect(spy).toHaveBeenLastCalledWith('/accounts-payable', expect.objectContaining({ method: 'POST', body: expect.objectContaining({ dueDate: '2031-01-10' }) }))
    await financeApi.collect('account', { ...body, rowVersion: 'account-version' }); expect(spy).toHaveBeenLastCalledWith('/accounts-receivable/account/collections', { method: 'POST', body: { ...body, rowVersion: 'account-version' } })
    await financeApi.pay('account', { ...body, rowVersion: 'account-version', expenseCategoryId: 'category' }); expect(spy).toHaveBeenLastCalledWith('/accounts-payable/account/payments', { method: 'POST', body: { ...body, rowVersion: 'account-version', expenseCategoryId: 'category' } })
    expect(spy).toHaveBeenCalledTimes(22)
  })
  it('preserva false y no envía filtros vacíos', () => expect(financeSearch({ page: 1, pageSize: 10, search: '', isVoided: false })).toBe('page=1&pageSize=10&isVoided=false'))
  it.each(['inactive_category', 'cancelled_service', 'use_receivable', 'advance_requires_confirmation', 'currency_mismatch', 'overpayment', 'voided_account', 'active_movements', 'receivable_lifecycle', 'financial_concurrency_conflict', 'financial_uniqueness_conflict', 'account_not_found'])('traduce %s sin mostrar información interna', async (code) => {
    const client = createApiClient('/api', vi.fn<typeof fetch>().mockResolvedValue(new Response(JSON.stringify({ code, title: 'INTERNAL SQL TRACE' }), { status: 409 })))
    await expect(client.request('/incomes')).rejects.not.toThrow('INTERNAL SQL TRACE')
  })
})
