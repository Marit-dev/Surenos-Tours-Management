// @vitest-environment jsdom
import { act } from 'react'
import { createRoot } from 'react-dom/client'
import type { Root } from 'react-dom/client'
import { MemoryRouter, Route, Routes, useLocation } from 'react-router'
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import { ApiError } from '../../services/api'
import { reportingApi } from '../../services/reporting'
import type { Dashboard } from '../../types/reporting'
import { dominicanToday, presetPeriod } from '../reports/model'
import DashboardPage from './DashboardPage'

vi.mock('../../hooks/useAuth', () => ({ useAuth: () => ({ user: { displayName: 'ana prueba', roles: ['Administrative'] } }) }))
vi.mock('../../services/reporting', () => ({ reportingApi: { dashboard: vi.fn(), services: vi.fn(), cashFlow: vi.fn(), accounts: vi.fn() } }))

const points = (n: number) => Array.from({ length: n }, (_, i) => ({ start: `2031-03-${String(i + 1).padStart(2, '0')}`, income: 0, expense: 0 }))
const dop = points(31).map((p, i) => i === 7 ? { ...p, income: 300 } : i === 5 ? { ...p, expense: 80 } : p)
const data: Dashboard = {
  from: '2031-03-01', to: '2031-03-31', today: '2031-03-15', granularity: 1, generatedAt: '2031-03-15T14:00:00Z',
  operations: { periodServices: 4, periodByStatus: [{ status: 1, count: 2 }, { status: 2, count: 1 }, { status: 3, count: 0 }, { status: 4, count: 0 }, { status: 5, count: 1 }], currentByStatus: [{ status: 1, count: 3 }, { status: 2, count: 1 }, { status: 3, count: 0 }, { status: 4, count: 0 }, { status: 5, count: 1 }], activeCustomers: 7, activeDrivers: 3, activeVehicles: 2, upcomingLegs: 5 },
  finance: [
    { currency: 1, income: 450, expense: 180, netCashFlow: 270, receivableOutstanding: 700, receivableOverdue: 700, overdueReceivables: 1, payableOutstanding: 400, payableOverdue: 0, overduePayables: 0 },
    { currency: 2, income: 20, expense: 35, netCashFlow: -15, receivableOutstanding: 0, receivableOverdue: 0, overdueReceivables: 0, payableOutstanding: 30, payableOverdue: 0, overduePayables: 0 },
  ],
  cashFlow: [{ currency: 1, points: dop }, { currency: 2, points: points(31) }],
  expensesByCategory: [{ categoryId: 'c1', categoryName: 'Combustible de prueba', currency: 1, amount: 80 }],
  upcomingLegs: [{ serviceId: 's1', serviceCode: 'SRV-PRUEBA', legType: 2, origin: 'Origen prueba', destination: 'Destino prueba', departureAt: '2031-03-20T14:00:00Z', status: 2 }],
  recentServices: [{ id: 's1', code: 'SRV-PRUEBA', customerName: 'Cliente de prueba', tripType: 2, status: 2, scheduledAt: '2031-03-10T14:00:00Z', agreedAmount: 1000, currency: 1 }],
  recentMovements: [{ id: 'm1', type: 1, amount: 300, currency: 1, occurredAt: '2031-03-08T14:00:00Z', description: 'Cobro de prueba', serviceId: 's1', serviceCode: 'SRV-PRUEBA', categoryName: null, accountId: 'a1' },
    { id: 'm2', type: 2, amount: 35, currency: 2, occurredAt: '2031-03-09T14:00:00Z', description: 'Gasto USD de prueba', serviceId: null, serviceCode: null, categoryName: 'Peaje de prueba', accountId: null }],
}
let root: Root, container: HTMLDivElement
beforeEach(() => {
  vi.resetAllMocks(); Object.assign(globalThis, { IS_REACT_ACT_ENVIRONMENT: true })
  container = document.createElement('div'); document.body.append(container); root = createRoot(container)
  vi.mocked(reportingApi.dashboard).mockResolvedValue(data)
})
afterEach(async () => { await act(async () => root.unmount()); container.remove() })
function Probe() { const l = useLocation(); return <output>{l.pathname + l.search}</output> }
async function render(path = '/inicio') { await act(async () => root.render(<MemoryRouter initialEntries={[path]}><Routes><Route path="*" element={<><DashboardPage /><Probe /></>} /></Routes></MemoryRouter>)) }
const text = () => container.textContent ?? ''
const button = (label: string) => Array.from(container.querySelectorAll('button')).find((b) => b.textContent === label)!

describe('dashboard ejecutivo', () => {
  it('consulta el mes actual dominicano y muestra indicadores calculados por la API', async () => {
    await render()
    const period = presetPeriod('month', dominicanToday())
    expect(reportingApi.dashboard).toHaveBeenCalledWith(period, expect.any(AbortSignal))
    expect(container.querySelector('h1')!.textContent).toMatch(/Ana\.$/)
    expect(text()).toContain('Servicios programados'); expect(container.querySelector('.ops-hero strong')!.textContent).toBe('4')
    expect(text()).toContain('Clientes activos7'); expect(text()).toContain('Próximos trayectos5')
    expect(container.querySelector('.net-card strong')!.textContent).toMatch(/270/)
    expect(text()).toContain('No equivale a utilidad contable')
    expect(text()).toMatch(/700[.,]00 vencido · 1 cuenta/)
    expect(container.querySelector('a[href="/servicios/nuevo"]')).not.toBeNull()
    expect(container.querySelector('a[href="/servicios/s1"]')).not.toBeNull()
    expect(container.querySelector('a[href="/ingresos/m1"]')).not.toBeNull()
    expect(text()).not.toContain('Gasto USD de prueba')
  })
  it('cambia de moneda sin mezclar importes ni volver a calcular en el navegador', async () => {
    await render()
    await act(async () => button('USD').click())
    expect(reportingApi.dashboard).toHaveBeenCalledTimes(1)
    expect(container.querySelector('output')!.textContent).toContain('moneda=2')
    expect(button('USD').getAttribute('aria-pressed')).toBe('true')
    expect(container.querySelector('.net-card')!.className).toContain('is-negative')
    expect(container.querySelector('.net-card strong')!.textContent).toMatch(/US\$|USD/)
    expect(text()).toContain('Gasto USD de prueba'); expect(text()).not.toContain('Cobro de prueba')
    expect(text()).toContain('Sin gastos en USD durante el período.')
    expect(text()).toContain('Sin movimientos vigentes en este período.')
  })
  it('muestra el gráfico con lectura por teclado, leyenda y tabla equivalente', async () => {
    await render()
    expect(Array.from(container.querySelectorAll('.chart-legend li')).map((l) => l.textContent)).toEqual(['Ingresos', 'Gastos'])
    expect(container.querySelectorAll('.chart-line')).toHaveLength(2)
    const svg = container.querySelector<SVGSVGElement>('.chart-plot svg')!
    await act(async () => { for (let i = 0; i < 8; i++) svg.dispatchEvent(new KeyboardEvent('keydown', { key: 'ArrowRight', bubbles: true })) })
    expect(container.querySelector('.chart-tooltip')!.textContent).toMatch(/300/)
    expect(container.querySelectorAll('.chart-table tbody tr')).toHaveLength(31)
    const bars = Array.from(container.querySelectorAll('.bar-list')[0]!.querySelectorAll('li')).map((l) => l.querySelector('.bar-value')!.textContent)
    expect(bars).toEqual(['2', '1', '0', '0', '1'])
  })
  it('valida el período personalizado antes de consultar', async () => {
    await render('/inicio?periodo=custom&desde=2031-03-31&hasta=2031-03-01')
    expect(reportingApi.dashboard).not.toHaveBeenCalled()
    expect(text()).toContain('Revisa el período')
  })
  it('informa errores y permite volver a consultar', async () => {
    vi.mocked(reportingApi.dashboard).mockRejectedValueOnce(new ApiError(503, 'database_unavailable', 'El servicio no está disponible temporalmente.'))
    await render()
    expect(container.querySelector('[role="alert"]')!.textContent).toContain('no está disponible')
    await act(async () => button('Volver a consultar').click())
    expect(reportingApi.dashboard).toHaveBeenCalledTimes(2)
    expect(container.querySelector('.ops-hero')).not.toBeNull()
  })
  it('presenta una base vacía sin errores', async () => {
    vi.mocked(reportingApi.dashboard).mockResolvedValue({ ...data, operations: { ...data.operations, periodServices: 0, periodByStatus: [], currentByStatus: [], upcomingLegs: 0 }, finance: data.finance.map((f) => ({ ...f, income: 0, expense: 0, netCashFlow: 0, receivableOutstanding: 0, receivableOverdue: 0, overdueReceivables: 0, payableOutstanding: 0 })), cashFlow: [{ currency: 1, points: points(31) }, { currency: 2, points: points(31) }], expensesByCategory: [], upcomingLegs: [], recentServices: [], recentMovements: [] })
    await render()
    expect(text()).toContain('No hay trayectos programados próximamente.'); expect(text()).toContain('Aún no hay servicios registrados.')
    expect(text()).toContain('No hay servicios programados en este período.'); expect(text()).toContain('Sin saldos vencidos')
  })
})
