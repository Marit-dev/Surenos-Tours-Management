// @vitest-environment jsdom
import { act } from 'react'
import { createRoot } from 'react-dom/client'
import type { Root } from 'react-dom/client'
import { MemoryRouter, Route, Routes, useLocation } from 'react-router'
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import { ApiError } from '../../services/api'
import { financeApi } from '../../services/finance'
import { transportApi } from '../../services/transport'
import type { FinancialAccount, FinancialWrite, Movement } from '../../types/finance'
import type { TransportService } from '../../types/transport'
import { CategoryFormPage, CategoryListPage } from './CategoryPages'
import { AccountDetailPage } from './FinanceDetailPages'
import FinanceFormPage from './FinanceFormPage'
import { MovementList } from './FinanceListPage'
import { FinancialActionDialog } from './FinancialActionDialog'

let roles = ['Administrator']
vi.mock('../../hooks/useAuth', () => ({ useAuth: () => ({ user: { roles } }) }))
vi.mock('../../services/finance', () => ({ financeApi: { categories: vi.fn(), category: vi.fn(), createCategory: vi.fn(), updateCategory: vi.fn(), categoryStatus: vi.fn(), movements: vi.fn(), movement: vi.fn(), createIncome: vi.fn(), createExpense: vi.fn(), voidMovement: vi.fn(), accounts: vi.fn(), account: vi.fn(), createPayable: vi.fn(), collect: vi.fn(), pay: vi.fn(), voidAccount: vi.fn() } }))
vi.mock('../../services/transport', () => ({ transportApi: { get: vi.fn(), list: vi.fn() } }))
const account: FinancialAccount = { id: 'account-test', counterparty: 'Cliente de prueba', description: 'Obligación de prueba', transportServiceId: 'service-test', serviceCode: 'SRV-TEST', originalAmount: 100, currency: 2, totalPaid: 40, outstandingBalance: 60, status: 2, dueDate: '2031-01-10', isOverdue: false, isVoided: false, voidReason: null, voidedAt: null, voidedByUserId: null, rowVersion: 'opaque-account' }
const movement: Movement = { id: 'movement-test', amount: 40, currency: 2, paymentMethod: 2, occurredAt: '2031-01-01T14:00:00Z', description: 'Abono de prueba', directServiceId: null, accountId: account.id, resolvedServiceId: account.transportServiceId, serviceCode: account.serviceCode, expenseCategoryId: null, expenseCategoryName: null, isVoided: false, voidReason: null, voidedAt: null, voidedByUserId: null, rowVersion: 'opaque-movement' }
const service: TransportService = { id: 'service-test', code: 'SRV-TEST', customerId: 'customer-test', customerName: 'Cliente de prueba', tripType: 1, passengerCount: 2, agreedAmount: 100, currency: 2, status: 2, legs: [], historicalLegs: [], accountReceivableId: account.id, rowVersion: 'service-version', availableActions: ['start'] }
let root: Root, container: HTMLDivElement
beforeEach(() => {
  vi.resetAllMocks(); roles = ['Administrator']; Object.assign(globalThis, { IS_REACT_ACT_ENVIRONMENT: true })
  container = document.createElement('div'); document.body.append(container); root = createRoot(container)
  Object.defineProperty(HTMLDialogElement.prototype, 'showModal', { configurable: true, value() { this.setAttribute('open', '') } })
  Object.defineProperty(HTMLDialogElement.prototype, 'close', { configurable: true, value() { this.removeAttribute('open') } })
  vi.mocked(financeApi.categories).mockResolvedValue({ items: [{ id: 'category-test', name: 'Categoría de prueba', isActive: true }], page: 1, pageSize: 10, totalCount: 11 })
  vi.mocked(financeApi.account).mockResolvedValue(account)
  vi.mocked(financeApi.movements).mockResolvedValue({ items: [movement, { ...movement, id: 'voided', description: 'Abono anulado de prueba', isVoided: true }], page: 1, pageSize: 10, totalCount: 2 })
  vi.mocked(transportApi.get).mockResolvedValue(service)
  vi.mocked(transportApi.list).mockResolvedValue({ items: [service, { ...service, id: 'cancelled', status: 5 }], page: 1, pageSize: 10, totalCount: 2 })
})
afterEach(async () => { await act(async () => root.unmount()); container.remove(); vi.useRealTimers() })
function LocationProbe() { const location = useLocation(); return <output>{location.pathname}</output> }
async function render(element: React.ReactNode, path = '/finanzas') { await act(async () => root.render(<MemoryRouter initialEntries={[path]}>{element}</MemoryRouter>)) }
async function input(id: string, value: string) {
  const field = container.querySelector<HTMLInputElement>('#' + id)!
  await act(async () => { Object.getOwnPropertyDescriptor(HTMLInputElement.prototype, 'value')!.set!.call(field, value); field.dispatchEvent(new Event('input', { bubbles: true })) })
}
async function select(id: string, value: string) { await act(async () => { const field = container.querySelector<HTMLSelectElement>('#' + id)!; field.value = value; field.dispatchEvent(new Event('change', { bubbles: true })) }) }
async function click(text: string) { await act(async () => { Array.from(container.querySelectorAll('button')).find((button) => button.textContent === text)!.click() }) }
async function submit() { await act(async () => container.querySelector('form')!.dispatchEvent(new Event('submit', { bubbles: true, cancelable: true }))) }
async function money(amount = '25.50') { await input('finance-amount', amount); await input('finance-occurred', '2031-01-01T10:00'); await input('finance-description', ' Operación de prueba ') }
async function chooseCategory() { await act(async () => container.querySelector<HTMLButtonElement>('#finance-category')!.click()); await act(async () => container.querySelector<HTMLButtonElement>('.customer-results button')!.click()) }

describe('interfaces financieras React', () => {
  it('registra ingreso independiente una sola vez con fecha explícita y cuerpo permitido', async () => {
    let resolve: (response: FinancialWrite) => void = () => {}
    vi.mocked(financeApi.createIncome).mockImplementation(() => new Promise((done) => { resolve = done }))
    await render(<><FinanceFormPage kind="incomes" /><LocationProbe /></>, '/ingresos/nuevo'); await money(); await select('finance-currency', '2'); await submit(); await submit()
    expect(financeApi.createIncome).toHaveBeenCalledTimes(1)
    expect(financeApi.createIncome).toHaveBeenCalledWith({ amount: 25.5, currency: 2, paymentMethod: 1, occurredAt: '2031-01-01T14:00:00.000Z', description: 'Operación de prueba' })
    expect(container.querySelector('#finance-service')).toBeNull(); expect(financeApi.collect).not.toHaveBeenCalled()
    await act(async () => resolve({ movement: { ...movement, accountId: null }, account: null })); expect(container.querySelector('output')!.textContent).toBe('/ingresos/movement-test')
  })
  it('exige categoría activa, selecciona por páginas y permite gasto directo al servicio válido', async () => {
    vi.mocked(financeApi.createExpense).mockResolvedValue({ movement, account: null })
    await render(<FinanceFormPage kind="expenses" />); await money(); await submit(); expect(financeApi.createExpense).not.toHaveBeenCalled(); expect(container.textContent).toContain('Selecciona una categoría activa')
    await act(async () => container.querySelector<HTMLButtonElement>('#finance-category')!.click())
    expect(financeApi.categories).toHaveBeenLastCalledWith(expect.objectContaining({ isActive: true, page: 1 }), expect.any(AbortSignal))
    await click('Siguiente'); expect(financeApi.categories).toHaveBeenLastCalledWith(expect.objectContaining({ page: 2 }), expect.any(AbortSignal))
    await act(async () => container.querySelector<HTMLButtonElement>('.customer-results button')!.click())
    await act(async () => container.querySelector<HTMLButtonElement>('#finance-service')!.click()); const choices = container.querySelectorAll<HTMLButtonElement>('.customer-results button'); expect(choices[1]!.disabled).toBe(true)
    await act(async () => choices[0]!.click()); await submit()
    expect(financeApi.createExpense).toHaveBeenCalledWith(expect.objectContaining({ expenseCategoryId: 'category-test', transportServiceId: service.id })); expect(financeApi.pay).not.toHaveBeenCalled()
  })
  it('registra obligación con acreedor y vencimiento literal, sin crear un gasto', async () => {
    vi.mocked(financeApi.createPayable).mockResolvedValue({ movement: null, account })
    await render(<><FinanceFormPage kind="payable" /><LocationProbe /></>); await input('finance-amount', '100'); await input('finance-creditor', ' Acreedor de prueba '); await input('finance-description', 'Obligación de prueba'); await input('finance-due', '2031-01-10'); await submit()
    expect(financeApi.createPayable).toHaveBeenCalledWith({ creditorName: 'Acreedor de prueba', description: 'Obligación de prueba', amount: 100, currency: 1, dueDate: '2031-01-10', transportServiceId: null }); expect(financeApi.createExpense).not.toHaveBeenCalled(); expect(container.querySelector('output')!.textContent).toBe('/cuentas-por-pagar/account-test')
  })
  it.each(['receivables', 'payables'] as const)('registra abono parcial y total de %s con moneda de cuenta, sin otro movimiento', async (kind) => {
    const response = { movement, account: { ...account, totalPaid: 100, outstandingBalance: 0, status: 3 as const, rowVersion: 'new-account' } }, saved = vi.fn()
    vi.mocked(financeApi.collect).mockResolvedValue(response); vi.mocked(financeApi.pay).mockResolvedValue(response)
    await render(<FinancialActionDialog action={{ type: 'settle', kind, account }} onClose={vi.fn()} onReload={vi.fn()} onSaved={saved} />)
    expect(container.querySelector('#finance-currency')).toBeNull(); await money('20'); if (kind === 'payables') await chooseCategory()
    expect(container.textContent).toContain('US$40.00'); await click(kind === 'receivables' ? 'Cobrar saldo completo' : 'Pagar saldo completo'); expect(container.querySelector<HTMLInputElement>('#finance-amount')!.value).toBe('60.00'); await submit()
    const method = kind === 'receivables' ? financeApi.collect : financeApi.pay
    expect(method).toHaveBeenCalledTimes(1); expect(method).toHaveBeenCalledWith(account.id, expect.objectContaining({ amount: 60, currency: account.currency, rowVersion: account.rowVersion })); expect(saved).toHaveBeenCalledWith(response)
    expect(financeApi.createIncome).not.toHaveBeenCalled(); expect(financeApi.createExpense).not.toHaveBeenCalled()
  })
  it('bloquea sobrepago local y ante conflicto consulta saldo sin sustituir el token ni reenviar', async () => {
    vi.mocked(financeApi.collect).mockRejectedValue(new ApiError(409, 'overpayment', 'Saldo cambió de prueba'))
    vi.mocked(financeApi.account).mockResolvedValue({ ...account, outstandingBalance: 10, rowVersion: 'new-server-token' })
    await render(<FinancialActionDialog action={{ type: 'settle', kind: 'receivables', account }} onClose={vi.fn()} onReload={vi.fn()} onSaved={vi.fn()} />)
    await money('61'); await submit(); expect(financeApi.collect).not.toHaveBeenCalled(); await input('finance-amount', '40'); await submit(); await submit()
    expect(financeApi.collect).toHaveBeenCalledTimes(1); expect(financeApi.collect).toHaveBeenCalledWith(account.id, expect.objectContaining({ rowVersion: 'opaque-account' })); expect(financeApi.account).toHaveBeenCalledWith('receivables', account.id, expect.any(AbortSignal)); expect(container.querySelector<HTMLInputElement>('#finance-amount')!.value).toBe('40'); expect(container.textContent).toContain('Saldo actual del servidor: US$10.00')
  })
  it('ante resultado incierto conserva formulario e impide duplicar hasta comprobar registros', async () => {
    vi.mocked(financeApi.createIncome).mockRejectedValue(new ApiError(0, 'network_error', 'Red de prueba'))
    await render(<FinanceFormPage kind="incomes" />); await money(); await submit(); await submit(); expect(financeApi.createIncome).toHaveBeenCalledTimes(1); expect(container.querySelector<HTMLInputElement>('#finance-description')!.value).toBe(' Operación de prueba ')
    await click('Ya comprobé los registros; permitir otro intento'); await submit(); expect(financeApi.createIncome).toHaveBeenCalledTimes(2)
  })
  it('anulación exige motivo y usa el token del movimiento, no el de su cuenta', async () => {
    vi.mocked(financeApi.voidMovement).mockResolvedValue({ movement: { ...movement, isVoided: true }, account: { ...account, outstandingBalance: 100, totalPaid: 0 } })
    const saved = vi.fn(); await render(<FinancialActionDialog action={{ type: 'voidMovement', kind: 'incomes', movement, account }} onClose={vi.fn()} onReload={vi.fn()} onSaved={saved} />); await submit(); expect(financeApi.voidMovement).not.toHaveBeenCalled()
    const field = container.querySelector<HTMLTextAreaElement>('textarea')!; await act(async () => { Object.getOwnPropertyDescriptor(HTMLTextAreaElement.prototype, 'value')!.set!.call(field, ' Corrección de prueba '); field.dispatchEvent(new Event('input', { bubbles: true })) }); await submit()
    expect(financeApi.voidMovement).toHaveBeenCalledWith('incomes', movement.id, { rowVersion: movement.rowVersion, reason: 'Corrección de prueba' }); expect(saved).toHaveBeenCalledWith(expect.objectContaining({ account: expect.objectContaining({ outstandingBalance: 100 }) }))
  })
  it('Administrative ve historial incluido anulado y no ve anulaciones exclusivas', async () => {
    roles = ['Administrative']; vi.mocked(financeApi.account).mockResolvedValue({ ...account, totalPaid: 0, status: 1 })
    await render(<Routes><Route path="/cuentas-por-pagar/:id" element={<AccountDetailPage kind="payables" />} /></Routes>, '/cuentas-por-pagar/account-test')
    expect(container.textContent).toContain('Abono anulado de prueba'); expect(container.textContent).toContain('Registrar pago'); expect(Array.from(container.querySelectorAll('button')).some((b) => b.textContent?.includes('Anular'))).toBe(false)
    expect(financeApi.movements).toHaveBeenCalledWith('expenses', expect.objectContaining({ accountId: account.id }), expect.any(AbortSignal)); expect(container.querySelector('progress')).not.toBeNull()
  })
  it.each([3, 4] as const)('cuenta con estado %s no ofrece abonos y distingue el neto de una anulación', async (status) => {
    vi.mocked(financeApi.account).mockResolvedValue({ ...account, status, totalPaid: status === 3 ? 100 : 0, outstandingBalance: status === 3 ? 0 : 100, isVoided: status === 4 })
    await render(<Routes><Route path="/cuentas-por-cobrar/:id" element={<AccountDetailPage kind="receivables" />} /></Routes>, '/cuentas-por-cobrar/account-test')
    expect(Array.from(container.querySelectorAll('button')).some((b) => b.textContent === 'Registrar cobro')).toBe(false)
    if (status === 4) { expect(container.textContent).toContain('Neto nominal histórico'); expect(container.querySelector('progress')).toBeNull() }
  })
  it('actualiza saldo, estado e historial a partir de la respuesta del cobro', async () => {
    vi.mocked(financeApi.collect).mockResolvedValue({ movement, account: { ...account, totalPaid: 100, outstandingBalance: 0, status: 3, rowVersion: 'new-version' } })
    await render(<Routes><Route path="/cuentas-por-cobrar/:id" element={<AccountDetailPage kind="receivables" />} /></Routes>, '/cuentas-por-cobrar/account-test'); await click('Registrar cobro'); await money('60'); await submit()
    expect(container.textContent).toContain('Pagada'); expect(container.textContent).toContain('Saldo actualizado por el servidor'); expect(financeApi.movements).toHaveBeenCalledTimes(2)
  })
  it('búsqueda en servidor reinicia página y cancela lecturas anteriores', async () => {
    vi.useFakeTimers(); vi.mocked(financeApi.movements).mockResolvedValue({ items: [movement], page: 2, pageSize: 10, totalCount: 11 })
    await render(<MovementList kind="incomes" />, '/ingresos?pagina=2&moneda=2&estado=vigentes')
    expect(financeApi.movements).toHaveBeenLastCalledWith('incomes', expect.objectContaining({ page: 2, currency: 2, isVoided: false }), expect.any(AbortSignal)); const signal = vi.mocked(financeApi.movements).mock.calls[0]![2]!
    await input('financial-search', 'prueba'); expect(signal.aborted).toBe(true); await act(async () => vi.advanceTimersByTimeAsync(300)); expect(financeApi.movements).toHaveBeenLastCalledWith('incomes', expect.objectContaining({ page: 1, search: 'prueba' }), expect.any(AbortSignal)); expect(container.textContent).toContain('Importes registrados por movimiento')
  })
  it('categorías usan cuadrícula y estado/página reales del servidor', async () => {
    await render(<CategoryListPage />, '/categorias-gastos?estado=inactivas'); expect(financeApi.categories).toHaveBeenLastCalledWith(expect.objectContaining({ isActive: false }), expect.any(AbortSignal)); expect(container.querySelector('.finance-category-grid')).not.toBeNull(); await click('Siguiente'); expect(financeApi.categories).toHaveBeenLastCalledWith(expect.objectContaining({ page: 2 }), expect.any(AbortSignal))
  })
  it('crea categoría con el único campo permitido y sin valores de producto ficticios', async () => {
    vi.mocked(financeApi.createCategory).mockResolvedValue({ id: 'category-test', name: 'Categoría UI de prueba', isActive: true }); await render(<CategoryFormPage />); await input('category-name', ' Categoría UI de prueba '); await submit(); expect(financeApi.createCategory).toHaveBeenCalledWith('Categoría UI de prueba')
  })
})
