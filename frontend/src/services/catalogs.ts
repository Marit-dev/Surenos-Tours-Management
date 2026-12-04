import { api } from './api'
import type { CatalogEntry, CatalogInput, CatalogKind, CatalogPage, CatalogQuery } from '../types/catalogs'

export function catalogSearch(query: CatalogQuery) {
  const parameters = new URLSearchParams({ page: String(query.page), pageSize: String(query.pageSize), search: query.search })
  if (query.status !== 'all') parameters.set('isActive', String(query.status === 'active'))
  return parameters.toString()
}

// Every request uses the existing cookie/CSRF/error transport. There is no second HTTP client.
export const catalogsApi = {
  list: (kind: CatalogKind, query: CatalogQuery, signal?: AbortSignal) => api.request<CatalogPage>(`/${kind}?${catalogSearch(query)}`, { ...(signal ? { signal } : {}) }),
  get: (kind: CatalogKind, id: string, signal?: AbortSignal) => api.request<CatalogEntry>(`/${kind}/${encodeURIComponent(id)}`, { ...(signal ? { signal } : {}) }),
  create: (kind: CatalogKind, body: CatalogInput) => api.request<CatalogEntry>(`/${kind}`, { method: 'POST', body }),
  update: (kind: CatalogKind, id: string, body: CatalogInput) => api.request<CatalogEntry>(`/${kind}/${encodeURIComponent(id)}`, { method: 'PUT', body }),
  status: (kind: CatalogKind, id: string, isActive: boolean) => api.request<CatalogEntry>(`/${kind}/${encodeURIComponent(id)}/status`, { method: 'PATCH', body: { isActive } }),
}
