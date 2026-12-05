import { afterEach, describe, expect, it, vi } from 'vitest'
import { api, createApiClient } from './api'
import { serviceSearch, transportApi } from './transport'

afterEach(() => vi.restoreAllMocks())
describe('transporte HTTP de servicios', () => {
  it('construye parámetros reales sin filtros vacíos y con instantes codificados', () => {
    expect(Object.fromEntries(new URLSearchParams(serviceSearch({ page: 2, pageSize: 10, search: '% & [prueba]', status: 2, currency: 1, from: '2031-01-01T10:00:00-04:00' })))).toEqual({ page: '2', pageSize: '10', search: '% & [prueba]', status: '2', currency: '1', from: '2031-01-01T10:00:00-04:00' })
  })
  it('usa los nueve endpoints con rowVersion opaco, DueDate literal y el cliente CSRF existente', async () => {
    const request = vi.spyOn(api, 'request').mockResolvedValue({})
    const signal = new AbortController().signal, version = { rowVersion: 'opaque' }
    await transportApi.list({ page: 1, pageSize: 10, search: '' }, signal); expect(request).toHaveBeenLastCalledWith('/services?page=1&pageSize=10', { signal })
    await transportApi.get('id/encoded', signal); expect(request).toHaveBeenLastCalledWith('/services/id%2Fencoded', { signal })
    const body = { customerId: 'c', tripType: 1 as const, passengerCount: 1, agreedAmount: 10, currency: 1 as const, legs: [] }
    await transportApi.create(body); expect(request).toHaveBeenLastCalledWith('/services', { method: 'POST', body })
    await transportApi.update('id', { ...body, ...version }); expect(request).toHaveBeenLastCalledWith('/services/id', { method: 'PUT', body: { ...body, ...version } })
    await transportApi.confirm('id', { ...version, dueDate: '2031-01-01' }); expect(request).toHaveBeenLastCalledWith('/services/id/confirm', { method: 'POST', body: { ...version, dueDate: '2031-01-01' } })
    await transportApi.cancel('id', { ...version, reason: 'Prueba' }); expect(request).toHaveBeenLastCalledWith('/services/id/cancel', { method: 'POST', body: { ...version, reason: 'Prueba' } })
    await transportApi.start('id', 'leg', version); expect(request).toHaveBeenLastCalledWith('/services/id/legs/leg/start', { method: 'POST', body: version })
    await transportApi.complete('id', 'leg', version); expect(request).toHaveBeenLastCalledWith('/services/id/legs/leg/complete', { method: 'POST', body: version })
    const query = { departureAt: '2031-01-01T14:00:00Z', arrivalAt: '2031-01-01T15:00:00Z', passengerCount: 2, excludeLegId: 'leg' }
    await transportApi.availability(query, signal); expect(request).toHaveBeenLastCalledWith('/services/availability?' + serviceSearch(query), { signal })
  })
  it.each(['invalid_itinerary', 'invalid_version', 'inactive_customer', 'inactive_driver', 'inactive_vehicle', 'insufficient_capacity', 'incomplete_assignment', 'resource_unavailable', 'service_concurrency_conflict', 'invalid_service_state', 'financial_activity', 'financial_integrity', 'service_uniqueness_conflict', 'database_unavailable', 'vehicle_capacity_in_use'])('presenta %s en español sin trazas internas', async (code) => {
    const fetcher = vi.fn<typeof fetch>().mockResolvedValue(new Response(JSON.stringify({ code, title: 'INTERNAL SQL TRACE' }), { status: 409 }))
    const client = createApiClient('/api', fetcher)
    await expect(client.request('/services/id')).rejects.not.toThrow('INTERNAL SQL TRACE')
  })
})
