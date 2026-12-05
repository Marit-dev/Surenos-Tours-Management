import { useCallback, useEffect, useState } from 'react'
import { catalogsApi } from '../../services/catalogs'
import type { CatalogKind, CatalogQuery } from '../../types/catalogs'
import { useResource } from '../../hooks/useResource'

export function useCatalogList(kind: CatalogKind, query: CatalogQuery, revision: number) {
  const { page, pageSize, search, status } = query
  const [settledSearch, setSettledSearch] = useState(search)
  useEffect(() => { const timer = window.setTimeout(() => setSettledSearch(search), 300); return () => window.clearTimeout(timer) }, [search])
  const load = useCallback((signal: AbortSignal) => catalogsApi.list(kind, { page, pageSize, search, status }, signal), [kind, page, pageSize, search, status])
  return useResource(JSON.stringify([kind, page, pageSize, search, status, revision]), load, search === settledSearch)
}

export function useCatalogEntry(kind: CatalogKind, id: string, revision = 0) {
  const load = useCallback((signal: AbortSignal) => catalogsApi.get(kind, id, signal), [kind, id])
  return useResource(JSON.stringify([kind, id, revision]), load)
}
