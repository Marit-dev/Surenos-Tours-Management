// @vitest-environment jsdom
import { act } from 'react'
import { createRoot } from 'react-dom/client'
import type { Root } from 'react-dom/client'
import { MemoryRouter } from 'react-router'
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import { ApiError } from '../../services/api'
import { catalogsApi } from '../../services/catalogs'
import { transportApi } from '../../services/transport'
import type { TransportService } from '../../types/transport'
import { CustomerPicker } from './CustomerPicker'
import { ServiceOperationDialog } from './ServiceDetailPage'
import { ServiceForm } from './ServiceFormPage'
import ServicesPage from './ServicesPage'

vi.mock('../../services/transport', () => ({ transportApi: { list: vi.fn(), get: vi.fn(), availability: vi.fn(), create: vi.fn(), update: vi.fn(), confirm: vi.fn(), cancel: vi.fn(), start: vi.fn(), complete: vi.fn() } }))
vi.mock('../../services/catalogs', () => ({ catalogsApi: { list: vi.fn() } }))
const service: TransportService = { id: 'service-test', code: 'SRV-TEST', customerId: 'customer-test', customerName: 'Cliente de prueba', tripType: 1, passengerCount: 2, agreedAmount: 100, currency: 1, status: 1, rowVersion: 'opaque-version', accountReceivableId: null, availableActions: ['edit', 'confirm', 'cancel'], historicalLegs: [], legs: [{ id: 'leg-test', legType: 1, origin: 'Origen de prueba', destination: 'Destino de prueba', departureAt: '2031-01-01T14:00:00Z', arrivalAt: '2031-01-01T15:00:00Z', driverId: null, vehicleId: null, driverName: null, licensePlate: null, status: 1 }] }
let root: Root, container: HTMLDivElement
beforeEach(() => {
  vi.resetAllMocks(); Object.assign(globalThis, { IS_REACT_ACT_ENVIRONMENT: true })
  container = document.createElement('div'); document.body.append(container); root = createRoot(container)
  Object.defineProperty(HTMLDialogElement.prototype, 'showModal', { configurable: true, value() { this.setAttribute('open', '') } })
  Object.defineProperty(HTMLDialogElement.prototype, 'close', { configurable: true, value() { this.removeAttribute('open') } })
  vi.mocked(transportApi.availability).mockResolvedValue({ drivers: [], vehicles: [] })
  vi.mocked(transportApi.list).mockResolvedValue({ items: [], page: 1, pageSize: 10, totalCount: 0 })
})
afterEach(async () => { await act(async () => root.unmount()); container.remove(); vi.useRealTimers() })
async function render(element: React.ReactNode, initial = '/servicios') { await act(async () => root.render(<MemoryRouter initialEntries={[initial]}>{element}</MemoryRouter>)) }
async function input(id: string, value: string) {
  const field = container.querySelector<HTMLInputElement>('#' + id)!
  await act(async () => { Object.getOwnPropertyDescriptor(HTMLInputElement.prototype, 'value')!.set!.call(field, value); field.dispatchEvent(new Event('input', { bubbles: true })) })
}
async function submit() { await act(async () => { container.querySelector('form')!.dispatchEvent(new Event('submit', { bubbles: true, cancelable: true })) }) }
async function click(text: string) { await act(async () => { Array.from(container.querySelectorAll('button')).find((button) => button.textContent === text)!.click() }) }

describe('pantallas React de servicios', () => {
  it('asocia validaciones del formulario de ida sin disparar una escritura', async () => {
    await render(<ServiceForm />); await submit()
    expect(container.textContent).toContain('Selecciona un cliente activo.'); expect(container.querySelectorAll('[aria-invalid="true"]').length).toBeGreaterThan(3)
    expect(transportApi.create).not.toHaveBeenCalled()
  })
  it('evita reenviar una creación de resultado incierto hasta consultar y decidir explícitamente', async () => {
    vi.mocked(catalogsApi.list).mockResolvedValue({ items: [{ id: 'customer', firstName: 'Cliente', lastName: 'Prueba', phone: '000', email: null, isActive: true }], page: 1, pageSize: 10, totalCount: 1 })
    vi.mocked(transportApi.create).mockRejectedValue(new ApiError(0, 'network_error', 'Error de transporte de prueba.'))
    await render(<ServiceForm />)
    await act(async () => container.querySelector<HTMLButtonElement>('#service-customer')!.click())
    await act(async () => container.querySelector<HTMLButtonElement>('.customer-results button')!.click())
    await input('service-passengers', '2'); await input('service-amount', '100.50')
    await input('outbound-origin', 'Origen de prueba'); await input('outbound-destination', 'Destino de prueba')
    await input('outbound-departure', '2031-01-01T10:00:00'); await input('outbound-arrival', '2031-01-01T11:00:00')
    await submit(); await submit()
    expect(transportApi.create).toHaveBeenCalledTimes(1)
    expect(container.textContent).toContain('Consulta el listado antes de volver a enviar')
    expect(container.querySelector<HTMLInputElement>('#outbound-origin')!.value).toBe('Origen de prueba')
    await click('Ya consulté el listado; permitir otro intento'); await submit(); expect(transportApi.create).toHaveBeenCalledTimes(2)
  })
  it('muestra y oculta el regreso en la misma página y advierte al retirarlo de edición', async () => {
    await render(<ServiceForm existing={{ ...service, tripType: 2, legs: [...service.legs, { ...service.legs[0]!, id: 'return', legType: 2 }] }} />)
    expect(container.textContent).toContain('Trayecto de regreso')
    await act(async () => container.querySelector<HTMLInputElement>('input[name="tripType"]')!.click())
    expect(container.textContent).not.toContain('Trayecto de regreso'); expect(container.textContent).toContain('se conservará en el historial')
  })
  it('previene doble envío y conserva valores y token obsoleto ante conflicto', async () => {
    let reject: (value: unknown) => void = () => {}
    vi.mocked(transportApi.update).mockImplementation(() => new Promise((_, fail) => { reject = fail }))
    await render(<ServiceForm existing={service} onReload={vi.fn()} />)
    await input('outbound-origin', 'Origen editado de prueba')
    await act(async () => { const form = container.querySelector('form')!; for (let i = 0; i < 2; i++) form.dispatchEvent(new Event('submit', { bubbles: true, cancelable: true })) })
    expect(transportApi.update).toHaveBeenCalledTimes(1)
    expect(transportApi.update).toHaveBeenCalledWith(service.id, expect.objectContaining({ rowVersion: service.rowVersion }))
    await act(async () => reject(new ApiError(409, 'service_concurrency_conflict', 'Versión obsoleta de prueba.')))
    expect(container.querySelector<HTMLInputElement>('#outbound-origin')!.value).toBe('Origen editado de prueba')
    expect(container.textContent).toContain('Tus cambios y la versión original se conservan')
    await click('Recargar formulario y descartar cambios locales'); expect(container.textContent).toContain('Conservar mis cambios')
  })
  it('consulta disponibilidad con exclusión propia, cancela lecturas obsoletas e invalida recursos', async () => {
    vi.useFakeTimers()
    vi.mocked(transportApi.availability).mockResolvedValueOnce({ drivers: [{ id: 'driver', label: 'Prueba' }], vehicles: [{ id: 'vehicle', licensePlate: 'TEST', description: 'Prueba', capacity: 2 }] }).mockResolvedValue({ drivers: [], vehicles: [] })
    await render(<ServiceForm existing={{ ...service, legs: [{ ...service.legs[0]!, driverId: 'driver', vehicleId: 'vehicle', driverName: 'Prueba', licensePlate: 'TEST' }] }} />)
    expect(transportApi.availability).toHaveBeenLastCalledWith(expect.objectContaining({ excludeLegId: 'leg-test', passengerCount: 2 }), expect.any(AbortSignal))
    const signal = vi.mocked(transportApi.availability).mock.calls[0]![1]!
    await input('service-passengers', '20')
    expect(signal.aborted).toBe(true)
    await act(async () => vi.advanceTimersByTimeAsync(300))
    expect(container.textContent).toContain('Este vehículo no está disponible')
    await submit(); expect(transportApi.update).not.toHaveBeenCalled()
    expect(transportApi.availability).toHaveBeenLastCalledWith(expect.objectContaining({ passengerCount: 20 }), expect.any(AbortSignal))
    const calls = vi.mocked(transportApi.availability).mock.calls.length
    await click('Actualizar disponibilidad del trayecto de ida')
    await act(async () => vi.advanceTimersByTimeAsync(300))
    expect(transportApi.availability).toHaveBeenCalledTimes(calls + 1)
    expect(container.querySelector<HTMLInputElement>('#service-passengers')!.value).toBe('20')
    expect(container.querySelector<HTMLSelectElement>('#outbound-vehicle')!.value).toBe('vehicle')
  })
  it('busca clientes reales por páginas y no carga todo el catálogo', async () => {
    vi.mocked(catalogsApi.list).mockResolvedValue({ items: [{ id: 'customer', firstName: 'Cliente', lastName: 'Prueba', phone: '000', email: null, isActive: true }], page: 1, pageSize: 10, totalCount: 11 })
    const selected = vi.fn()
    await render(<CustomerPicker value="" label="" onChange={selected} />)
    await act(async () => container.querySelector<HTMLButtonElement>('#service-customer')!.click())
    expect(catalogsApi.list).toHaveBeenLastCalledWith('customers', { page: 1, pageSize: 10, search: '', status: 'active' }, expect.any(AbortSignal))
    await click('Más clientes')
    expect(catalogsApi.list).toHaveBeenLastCalledWith('customers', expect.objectContaining({ page: 2 }), expect.any(AbortSignal))
    await act(async () => container.querySelector<HTMLButtonElement>('.customer-results button')!.click())
    expect(selected).toHaveBeenCalledWith('customer', 'Cliente Prueba')
  })
  it('pasa filtros al servidor, espera la búsqueda y cancela consultas', async () => {
    vi.useFakeTimers()
    vi.mocked(transportApi.list).mockResolvedValue({ items: [service], page: 2, pageSize: 10, totalCount: 11 })
    await render(<ServicesPage />, '/servicios?pagina=2&moneda=2&estado=1')
    expect(transportApi.list).toHaveBeenLastCalledWith(expect.objectContaining({ page: 2, currency: 2, status: 1 }), expect.any(AbortSignal))
    const signal = vi.mocked(transportApi.list).mock.calls[0]![1]!
    await input('services-search', 'prueba')
    expect(signal.aborted).toBe(true)
    await act(async () => vi.advanceTimersByTimeAsync(300))
    expect(transportApi.list).toHaveBeenLastCalledWith(expect.objectContaining({ page: 1, search: 'prueba' }), expect.any(AbortSignal))
  })
  it('confirma con DueDate literal, rowVersion opaco y solo una petición pendiente', async () => {
    let resolve: (value: TransportService) => void = () => {}
    vi.mocked(transportApi.confirm).mockImplementation(() => new Promise((done) => { resolve = done }))
    const saved = vi.fn()
    await render(<ServiceOperationDialog operation={{ kind: 'confirm', service }} onClose={vi.fn()} onRefresh={vi.fn()} onSaved={saved} />)
    await input('service-due-date', '2031-02-01')
    await submit(); await submit()
    expect(transportApi.confirm).toHaveBeenCalledTimes(1); expect(transportApi.confirm).toHaveBeenCalledWith(service.id, { rowVersion: service.rowVersion, dueDate: '2031-02-01' })
    const confirmed = { ...service, status: 2 as const, accountReceivableId: 'account-from-api', rowVersion: 'new-opaque' }
    await act(async () => resolve(confirmed)); expect(saved).toHaveBeenCalledWith(confirmed, expect.stringContaining('no se registró un ingreso'))
  })
  it.each(['start', 'complete'] as const)('usa la respuesta y versión reales al ejecutar %s', async (kind) => {
    const saved = vi.fn(); vi.mocked(transportApi[kind]).mockResolvedValue({ ...service, rowVersion: 'next' })
    await render(<ServiceOperationDialog operation={{ kind, service, leg: service.legs[0] }} onClose={vi.fn()} onRefresh={vi.fn()} onSaved={saved} />)
    await submit(); expect(transportApi[kind]).toHaveBeenCalledWith(service.id, 'leg-test', { rowVersion: service.rowVersion }); expect(saved).toHaveBeenCalledWith(expect.objectContaining({ rowVersion: 'next' }), expect.any(String))
  })
  it('cancelación exige motivo y conserva los datos ante protección financiera', async () => {
    vi.mocked(transportApi.cancel).mockRejectedValue(new ApiError(409, 'financial_activity', 'Obligaciones financieras de prueba.'))
    await render(<ServiceOperationDialog operation={{ kind: 'cancel', service }} onClose={vi.fn()} onRefresh={vi.fn()} onSaved={vi.fn()} />)
    await submit(); expect(transportApi.cancel).not.toHaveBeenCalled()
    const field = container.querySelector<HTMLTextAreaElement>('textarea')!
    await act(async () => { Object.getOwnPropertyDescriptor(HTMLTextAreaElement.prototype, 'value')!.set!.call(field, 'Motivo de prueba'); field.dispatchEvent(new Event('input', { bubbles: true })) })
    await submit(); expect(transportApi.cancel).toHaveBeenCalledWith(service.id, { rowVersion: service.rowVersion, reason: 'Motivo de prueba' }); expect(field.value).toBe('Motivo de prueba'); expect(container.textContent).toContain('Obligaciones financieras de prueba.')
  })
})
