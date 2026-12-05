import { api } from './api'
import type { Availability, AvailabilityQuery, CancelInput, ConfirmInput, ServiceInput, ServicePage, ServiceQuery, TransportService, VersionInput } from '../types/transport'

export function serviceSearch(query: ServiceQuery | AvailabilityQuery) {
  const result = new URLSearchParams()
  for (const [key, value] of Object.entries(query)) if (value !== undefined && value !== '') result.set(key, String(value))
  return result.toString()
}
const path = (id: string) => '/services/' + encodeURIComponent(id)
export const transportApi = {
  list: (query: ServiceQuery, signal?: AbortSignal) => api.request<ServicePage>('/services?' + serviceSearch(query), { ...(signal ? { signal } : {}) }),
  get: (id: string, signal?: AbortSignal) => api.request<TransportService>(path(id), { ...(signal ? { signal } : {}) }),
  create: (body: ServiceInput) => api.request<TransportService>('/services', { method: 'POST', body }),
  update: (id: string, body: ServiceInput) => api.request<TransportService>(path(id), { method: 'PUT', body }),
  availability: (query: AvailabilityQuery, signal?: AbortSignal) => api.request<Availability>('/services/availability?' + serviceSearch(query), { ...(signal ? { signal } : {}) }),
  confirm: (id: string, body: ConfirmInput) => api.request<TransportService>(path(id) + '/confirm', { method: 'POST', body }),
  cancel: (id: string, body: CancelInput) => api.request<TransportService>(path(id) + '/cancel', { method: 'POST', body }),
  start: (id: string, legId: string, body: VersionInput) => api.request<TransportService>(path(id) + '/legs/' + encodeURIComponent(legId) + '/start', { method: 'POST', body }),
  complete: (id: string, legId: string, body: VersionInput) => api.request<TransportService>(path(id) + '/legs/' + encodeURIComponent(legId) + '/complete', { method: 'POST', body }),
}
