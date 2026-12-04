// @vitest-environment jsdom
import { act } from 'react'
import { createRoot } from 'react-dom/client'
import type { Root } from 'react-dom/client'
import { MemoryRouter, Route, Routes } from 'react-router'
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import { ApiError } from '../../services/api'
import { catalogsApi } from '../../services/catalogs'
import type { CatalogEntry, CatalogKind } from '../../types/catalogs'
import { CatalogForm } from './CatalogFormPage'
import CatalogListPage from './CatalogListPage'
import { CatalogStatusDialog } from './CatalogDetailPage'

vi.mock('../../services/catalogs', () => ({ catalogsApi: { list: vi.fn(), get: vi.fn(), create: vi.fn(), update: vi.fn(), status: vi.fn() } }))
const record: CatalogEntry = { id: 'test-id', firstName: 'Cliente', lastName: 'De prueba', phone: '000', email: null, isActive: true }
let container: HTMLDivElement
let root: Root
beforeEach(() => {
  vi.resetAllMocks()
  Object.assign(globalThis, { IS_REACT_ACT_ENVIRONMENT: true })
  container = document.createElement('div'); document.body.append(container); root = createRoot(container)
  Object.defineProperty(HTMLDialogElement.prototype, 'showModal', { configurable: true, value() { this.setAttribute('open', '') } })
  Object.defineProperty(HTMLDialogElement.prototype, 'close', { configurable: true, value() { this.removeAttribute('open') } })
})
afterEach(async () => { await act(async () => root.unmount()); container.remove(); vi.useRealTimers() })
async function render(element: React.ReactNode, initial = '/clientes') {
  await act(async () => root.render(<MemoryRouter initialEntries={[initial]}>{element}</MemoryRouter>))
}
async function fill(name: string, value: string) {
  const input = container.querySelector<HTMLInputElement>(`[name="${name}"]`)!
  await act(async () => { Object.getOwnPropertyDescriptor(HTMLInputElement.prototype, 'value')!.set!.call(input, value); input.dispatchEvent(new Event('input', { bubbles: true })) })
}
async function submit() { await act(async () => { container.querySelector('form')!.dispatchEvent(new Event('submit', { bubbles: true, cancelable: true })) }) }

describe('pantallas reales de catálogos', () => {
  it.each<CatalogKind>(['customers', 'drivers', 'vehicles'])('asocia errores de obligatorios sin enviar %s', async (kind) => {
    await render(<CatalogForm kind={kind} />)
    await submit()
    expect(container.querySelectorAll('[aria-invalid="true"]').length).toBeGreaterThan(0)
    expect(catalogsApi.create).not.toHaveBeenCalled()
    expect(document.activeElement?.getAttribute('aria-invalid')).toBe('true')
  })
  it('impide doble envío, conserva datos al fallar y permite reintentar una sola vez', async () => {
    let reject: (reason: unknown) => void = () => {}
    vi.mocked(catalogsApi.create).mockImplementationOnce(() => new Promise((_, failure) => { reject = failure }))
    await render(<CatalogForm kind="customers" />)
    await fill('firstName', 'Cliente'); await fill('lastName', 'Prueba'); await fill('phone', '000')
    await act(async () => { const form = container.querySelector('form')!; for (let i = 0; i < 2; i++) form.dispatchEvent(new Event('submit', { bubbles: true, cancelable: true })) })
    expect(catalogsApi.create).toHaveBeenCalledTimes(1)
    expect(container.querySelector<HTMLButtonElement>('button[type="submit"]')!.disabled).toBe(true)
    await act(async () => reject(new ApiError(409, 'catalog_concurrency_conflict', 'Conflicto de prueba.')))
    expect(container.textContent).toContain('Conflicto de prueba.')
    expect(container.querySelector<HTMLInputElement>('[name="firstName"]')!.value).toBe('Cliente')
    vi.mocked(catalogsApi.create).mockResolvedValueOnce(record)
    await submit(); expect(catalogsApi.create).toHaveBeenCalledTimes(2)
  })
  it('marca la placa duplicada como error de campo sin borrar el formulario', async () => {
    vi.mocked(catalogsApi.create).mockRejectedValue(new ApiError(409, 'duplicate_license_plate', 'La placa ya está registrada.'))
    await render(<CatalogForm kind="vehicles" />)
    await fill('licensePlate', 'TEST'); await fill('description', 'Prueba'); await fill('capacity', '2'); await submit()
    expect(container.querySelector<HTMLInputElement>('[name="licensePlate"]')!.getAttribute('aria-invalid')).toBe('true')
    expect(container.querySelector<HTMLInputElement>('[name="description"]')!.value).toBe('Prueba')
  })
  it('muestra carga, vacío y error, y vuelve a consultar al reintentar', async () => {
    let resolve: (value: Awaited<ReturnType<typeof catalogsApi.list>>) => void = () => {}
    vi.mocked(catalogsApi.list).mockImplementationOnce(() => new Promise((done) => { resolve = done }))
    await render(<CatalogListPage kind="customers" />)
    expect(container.textContent).toContain('Consultando clientes')
    await act(async () => resolve({ items: [], page: 1, pageSize: 10, totalCount: 0 }))
    expect(container.textContent).toContain('Aún no hay registros')
    await act(async () => root.unmount()); root = createRoot(container)
    vi.mocked(catalogsApi.list).mockRejectedValueOnce(new ApiError(0, 'network_error', 'Sin conexión.')).mockResolvedValueOnce({ items: [record], page: 1, pageSize: 10, totalCount: 1 })
    await render(<CatalogListPage kind="customers" />)
    expect(container.textContent).toContain('Sin conexión.')
    await act(async () => Array.from(container.querySelectorAll('button')).find((button) => button.textContent === 'Volver a consultar')!.click())
    expect(container.textContent).toContain('Cliente De prueba')
  })
  it('espera 300 ms y cancela lecturas obsoletas al buscar en servidor', async () => {
    vi.useFakeTimers()
    vi.mocked(catalogsApi.list).mockResolvedValue({ items: [], page: 1, pageSize: 10, totalCount: 0 })
    await render(<CatalogListPage kind="customers" />)
    const firstSignal = vi.mocked(catalogsApi.list).mock.calls[0]![2]!
    const input = container.querySelector<HTMLInputElement>('input[type="search"]')!
    await act(async () => { Object.getOwnPropertyDescriptor(HTMLInputElement.prototype, 'value')!.set!.call(input, 'global'); input.dispatchEvent(new Event('input', { bubbles: true })) })
    expect(firstSignal.aborted).toBe(true)
    expect(catalogsApi.list).toHaveBeenCalledTimes(1)
    await act(async () => vi.advanceTimersByTimeAsync(300))
    expect(catalogsApi.list).toHaveBeenLastCalledWith('customers', expect.objectContaining({ page: 1, search: 'global' }), expect.any(AbortSignal))
    expect(container.textContent).toContain('No encontramos coincidencias')
  })
  it('corrige una página vacía tras una mutación y consulta datos nuevos al volver al listado', async () => {
    vi.mocked(catalogsApi.list).mockResolvedValueOnce({ items: [], page: 2, pageSize: 10, totalCount: 1 }).mockResolvedValue({ items: [record], page: 1, pageSize: 10, totalCount: 1 })
    await render(<CatalogListPage kind="customers" />, '/clientes?pagina=2&estado=active')
    expect(catalogsApi.list).toHaveBeenLastCalledWith('customers', expect.objectContaining({ page: 1, status: 'active' }), expect.any(AbortSignal))
    expect(container.textContent).toContain('Cliente De prueba')
  })
  it('mantiene el diálogo y el estado cuando la API rechaza una desactivación', async () => {
    vi.mocked(catalogsApi.status).mockRejectedValue(new ApiError(409, 'catalog_in_use', 'Hay operaciones abiertas.'))
    const saved = vi.fn()
    await render(<CatalogStatusDialog kind="customers" entry={record} onClose={vi.fn()} onSaved={saved} />)
    await submit()
    expect(saved).not.toHaveBeenCalled(); expect(container.textContent).toContain('Hay operaciones abiertas.')
    expect(catalogsApi.status).toHaveBeenCalledWith('customers', record.id, false)
  })
  it('tras guardar navega a la ficha con confirmación; remontar el listado obtiene datos actualizados', async () => {
    vi.mocked(catalogsApi.create).mockResolvedValue(record)
    await render(<Routes><Route path="/clientes" element={<CatalogForm kind="customers" />} /><Route path="/clientes/:id" element={<h1>Ficha guardada</h1>} /></Routes>)
    await fill('firstName', 'Cliente'); await fill('lastName', 'Prueba'); await fill('phone', '000'); await submit()
    expect(container.textContent).toContain('Ficha guardada')
    await act(async () => root.unmount()); root = createRoot(container)
    vi.mocked(catalogsApi.list).mockResolvedValue({ items: [record], page: 1, pageSize: 10, totalCount: 1 })
    await render(<CatalogListPage kind="customers" />)
    expect(catalogsApi.list).toHaveBeenCalledTimes(1)
    expect(container.textContent).toContain('Cliente De prueba')
  })
})
