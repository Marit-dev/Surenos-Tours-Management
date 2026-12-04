import { afterEach, describe, expect, it, vi } from 'vitest'
import { api, createApiClient } from './api'
import { catalogsApi, catalogSearch } from './catalogs'
import type { CatalogKind } from '../types/catalogs'

afterEach(() => vi.restoreAllMocks())
describe('integración HTTP de catálogos', () => {
  it('construye filtros codificados, total paginado y ausencia de estado cuando corresponde', () => {
    const parameters = new URLSearchParams(catalogSearch({ page: 2, pageSize: 10, search: '% _ & [prueba]', status: 'inactive' }))
    expect(Object.fromEntries(parameters)).toEqual({ page: '2', pageSize: '10', search: '% _ & [prueba]', isActive: 'false' })
    expect(catalogSearch({ page: 1, pageSize: 10, search: '', status: 'all' })).not.toContain('isActive')
  })
  it.each<CatalogKind>(['customers', 'drivers', 'vehicles'])('usa el cliente existente y los verbos del contrato %s', async (kind) => {
    const request = vi.spyOn(api, 'request').mockResolvedValue({})
    const signal = new AbortController().signal
    const body = { licensePlate: 'TEST', description: 'Prueba', capacity: 1 }
    await catalogsApi.list(kind, { page: 2, pageSize: 10, search: 'prueba', status: 'active' }, signal)
    expect(request).toHaveBeenLastCalledWith(`/${kind}?page=2&pageSize=10&search=prueba&isActive=true`, { signal })
    await catalogsApi.get(kind, 'test/id', signal)
    expect(request).toHaveBeenLastCalledWith(`/${kind}/test%2Fid`, { signal })
    await catalogsApi.create(kind, body); expect(request).toHaveBeenLastCalledWith(`/${kind}`, { method: 'POST', body })
    await catalogsApi.update(kind, 'id', body); expect(request).toHaveBeenLastCalledWith(`/${kind}/id`, { method: 'PUT', body })
    await catalogsApi.status(kind, 'id', false); expect(request).toHaveBeenLastCalledWith(`/${kind}/id/status`, { method: 'PATCH', body: { isActive: false } })
  })
  it.each(['duplicate_license_plate', 'catalog_in_use', 'catalog_not_found', 'catalog_concurrency_conflict'])('traduce %s sin revelar el mensaje interno', async (code) => {
    const fetcher = vi.fn<typeof fetch>().mockResolvedValue(new Response(JSON.stringify({ code, title: 'INTERNAL SQL TRACE', errors: { Capacity: ['internal'] } }), { status: code === 'catalog_not_found' ? 404 : 409 }))
    const client = createApiClient('/api', fetcher)
    await expect(client.request('/vehicles/id')).rejects.toMatchObject({ code, fields: ['Capacity'] })
    await expect(client.request('/vehicles/id')).rejects.not.toThrow('INTERNAL SQL TRACE')
  })
})
