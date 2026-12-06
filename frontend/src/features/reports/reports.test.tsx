// @vitest-environment jsdom
import { act } from 'react'
import { createRoot } from 'react-dom/client'
import type { Root } from 'react-dom/client'
import { MemoryRouter, Route, Routes, useLocation } from 'react-router'
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import { ApiError } from '../../services/api'
import { reportingApi } from '../../services/reporting'
import type { AccountReport, CashFlowReport, ServiceReport } from '../../types/reporting'
import { AccountsReportPage, CashFlowReportPage, ServicesReportPage } from './ReportsPages'

vi.mock('../../services/reporting', () => ({ reportingApi: { dashboard: vi.fn(), services: vi.fn(), cashFlow: vi.fn(), accounts: vi.fn() } }))
const services: ServiceReport = { items: [{ id: 's1', code: 'SRV-PRUEBA', customerId: 'c1', customerName: 'Cliente de prueba', tripType: 2, scheduledAt: '2031-03-10T14:00:00Z', status: 2, agreedAmount: 1000, currency: 1 }], page: 1, pageSize: 20, totalCount: 41,
  totals: [{ currency: 1, count: 40, cancelledCount: 2, agreedAmount: 123456.78 }, { currency: 2, count: 1, cancelledCount: 0, agreedAmount: 50 }] }
const cash: CashFlowReport = { from: '2031-03-01', to: '2031-03-31', currency: 1, income: 450, expense: 180, netCashFlow: 270, incomeCount: 2, expenseCount: 2, page: 1, pageSize: 20, totalCount: 4,
  items: [{ id: 'm1', type: 1, amount: 300, paymentMethod: 1, occurredAt: '2031-03-08T14:00:00Z', description: 'Cobro de prueba', serviceId: 's1', serviceCode: 'SRV-PRUEBA', categoryName: null, accountId: 'a1' },
    { id: 'm2', type: 2, amount: 80, paymentMethod: 1, occurredAt: '2031-03-06T14:00:00Z', description: 'Gasto de prueba', serviceId: null, serviceCode: null, categoryName: 'Combustible de prueba', accountId: null }] }
const accounts: AccountReport = { items: [{ id: 'a1', counterparty: 'Cliente de prueba', concept: 'Servicio SRV-PRUEBA', serviceId: 's1', serviceCode: 'SRV-PRUEBA', originalAmount: 1000, totalPaid: 300, outstandingBalance: 700, dueDate: '2020-01-01', isOverdue: true, status: 2, currency: 1 },
  { id: 'a2', counterparty: 'Cliente anulado de prueba', concept: 'Servicio SRV-ANULADO', serviceId: 's2', serviceCode: 'SRV-ANULADO', originalAmount: 200, totalPaid: 0, outstandingBalance: 0, dueDate: null, isOverdue: false, status: 4, currency: 1 }],
  page: 1, pageSize: 20, totalCount: 2, totals: [{ currency: 1, count: 1, originalAmount: 1000, totalPaid: 300, outstandingBalance: 700, overdueBalance: 700 }] }
let root: Root, container: HTMLDivElement
beforeEach(() => {
  vi.resetAllMocks(); Object.assign(globalThis, { IS_REACT_ACT_ENVIRONMENT: true })
  container = document.createElement('div'); document.body.append(container); root = createRoot(container)
  vi.mocked(reportingApi.services).mockResolvedValue(services); vi.mocked(reportingApi.cashFlow).mockResolvedValue(cash); vi.mocked(reportingApi.accounts).mockResolvedValue(accounts)
})
afterEach(async () => { await act(async () => root.unmount()); container.remove() })
function Probe() { const l = useLocation(); return <output>{l.pathname + l.search}</output> }
async function render(element: React.ReactNode, path: string) { await act(async () => root.unmount()); root = createRoot(container); await act(async () => root.render(<MemoryRouter initialEntries={[path]}><Routes><Route path="*" element={<>{element}<Probe /></>} /></Routes></MemoryRouter>)) }
async function select(id: string, value: string) { await act(async () => { const f = container.querySelector<HTMLSelectElement>('#' + id)!; f.value = value; f.dispatchEvent(new Event('change', { bubbles: true })) }) }
const button = (label: string) => Array.from(container.querySelectorAll('button')).find((b) => b.textContent === label)!
const text = () => container.textContent ?? ''

describe('reportes', () => {
  it('servicios: totales del backend por moneda, independientes de la página visible', async () => {
    await render(<ServicesReportPage />, '/reportes/servicios?periodo=custom&desde=2031-03-01&hasta=2031-03-31')
    expect(reportingApi.services).toHaveBeenLastCalledWith({ page: 1, pageSize: 20, from: '2031-03-01', to: '2031-03-31' }, expect.any(AbortSignal))
    expect(text()).toMatch(/123,456\.78/); expect(text()).toContain('DOP · 40 servicios'); expect(text()).toContain('2 cancelados')
    expect(container.querySelectorAll('.report-table tbody tr')).toHaveLength(1)
    expect(container.querySelector('a[href="/servicios/s1"]')).not.toBeNull()
    await act(async () => button('Siguiente').click())
    expect(reportingApi.services).toHaveBeenLastCalledWith(expect.objectContaining({ page: 2 }), expect.any(AbortSignal))
    await select('report-service-status', '5')
    expect(reportingApi.services).toHaveBeenLastCalledWith(expect.objectContaining({ page: 1, status: 5 }), expect.any(AbortSignal))
    expect(container.querySelector('nav[aria-label="Reportes disponibles"] a.is-active')!.textContent).toBe('Servicios')
  })
  it('flujo de efectivo: siempre consulta una sola moneda y muestra el neto calculado por la API', async () => {
    await render(<CashFlowReportPage />, '/reportes/flujo-de-efectivo')
    expect(reportingApi.cashFlow).toHaveBeenLastCalledWith(expect.objectContaining({ currency: 1, page: 1 }), expect.any(AbortSignal))
    expect(container.querySelector('.cash-net strong')!.textContent).toMatch(/270/)
    expect(text()).toContain('movimientos anulados excluidos'); expect(text()).toContain('Cobro de cuenta')
    expect(container.querySelector('a[href="/gastos/m2"]')).not.toBeNull()
    await act(async () => button('USD').click())
    expect(reportingApi.cashFlow).toHaveBeenLastCalledWith(expect.objectContaining({ currency: 2 }), expect.any(AbortSignal))
    await select('report-cash-type', '2')
    expect(reportingApi.cashFlow).toHaveBeenLastCalledWith(expect.objectContaining({ currency: 2, type: 2 }), expect.any(AbortSignal))
  })
  it('cuentas: saldos derivados, vencidas y anuladas fuera de los totales', async () => {
    await render(<AccountsReportPage kind="receivables" />, '/reportes/cuentas-por-cobrar')
    expect(reportingApi.accounts).toHaveBeenLastCalledWith('receivables', { page: 1, pageSize: 20 }, expect.any(AbortSignal))
    expect(text()).toContain('DOP · 1 cuenta vigente'); expect(container.querySelector('.report-total-card strong')!.textContent).toMatch(/700/)
    expect(container.querySelector('a[href="/cuentas-por-cobrar/a1"]')).not.toBeNull()
    expect(container.querySelector('tr.is-cancelled')!.textContent).toContain('Anulada')
    expect(container.querySelector('td.finance-overdue')).not.toBeNull()
    await select('report-receivables-overdue', 'si')
    expect(reportingApi.accounts).toHaveBeenLastCalledWith('receivables', expect.objectContaining({ overdue: true }), expect.any(AbortSignal))
  })
  it('cuentas por pagar: estado vacío, validación de fechas y errores', async () => {
    vi.mocked(reportingApi.accounts).mockResolvedValueOnce({ items: [], page: 1, pageSize: 20, totalCount: 0, totals: [] })
    await render(<AccountsReportPage kind="payables" />, '/reportes/cuentas-por-pagar')
    expect(text()).toContain('No hay resultados para estos filtros')
    vi.mocked(reportingApi.accounts).mockClear()
    await render(<AccountsReportPage kind="payables" />, '/reportes/cuentas-por-pagar?desde=2031-02-01&hasta=2031-01-01')
    expect(reportingApi.accounts).not.toHaveBeenCalled(); expect(text()).toContain('Revisa las fechas de vencimiento')
    vi.mocked(reportingApi.accounts).mockRejectedValueOnce(new ApiError(403, 'forbidden', 'Tu perfil no tiene permiso para acceder a esta información.'))
    await render(<AccountsReportPage kind="payables" />, '/reportes/cuentas-por-pagar?moneda=2')
    expect(reportingApi.accounts).toHaveBeenLastCalledWith('payables', { page: 1, pageSize: 20, currency: 2 }, expect.any(AbortSignal))
    expect(container.querySelector('[role="alert"]')!.textContent).toContain('no tiene permiso')
  })
})
