import { useCallback, useEffect, useState } from 'react'
import { catalogsApi } from '../../services/catalogs'
import { messageOf } from '../../services/api'
import type { CatalogKind, CatalogQuery } from '../../types/catalogs'

function useResource<T>(key: string, load: (signal: AbortSignal) => Promise<T>, enabled = true) {
  const [state, setState] = useState<{ key: string; data: T | null; error: string } | null>(null)
  useEffect(() => {
    if (!enabled) return
    const controller = new AbortController()
    load(controller.signal).then((data) => { if (!controller.signal.aborted) setState({ key, data, error: '' }) })
      .catch((failure: unknown) => { if (!controller.signal.aborted) setState({ key, data: null, error: messageOf(failure) }) })
    return () => controller.abort()
  }, [key, load, enabled])
  return { data: state?.key === key && enabled ? state.data : null, error: state?.key === key && enabled ? state.error : '', loading: !enabled || state?.key !== key }
}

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
