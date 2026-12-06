import { useCallback, useEffect, useRef, useState } from 'react'
import { useResource, useSettled } from '../../hooks/useResource'
import { ApiError, messageOf } from '../../services/api'
import { financeApi } from '../../services/finance'
import { transportApi } from '../../services/transport'
import type { AccountKind, AccountQuery, CategoryQuery, MovementKind, MovementQuery } from '../../types/finance'

export function useCategories(query: CategoryQuery, revision = 0) {
  const key = JSON.stringify(query), settled = useSettled(query.search ?? '')
  const load = useCallback((signal: AbortSignal) => financeApi.categories(JSON.parse(key) as CategoryQuery, signal), [key])
  return useResource(JSON.stringify([key, revision]), load, settled)
}
export function useCategory(id: string, revision = 0) { const load = useCallback((signal: AbortSignal) => financeApi.category(id, signal), [id]); return useResource(JSON.stringify([id, revision]), load) }
export function useMovements(kind: MovementKind, query: MovementQuery, revision = 0, valid = true) {
  const key = JSON.stringify(query), settled = useSettled(query.search ?? '')
  const load = useCallback((signal: AbortSignal) => financeApi.movements(kind, JSON.parse(key) as MovementQuery, signal), [kind, key])
  return useResource(JSON.stringify([kind, key, revision]), load, settled && valid)
}
export function useMovement(kind: MovementKind, id: string, revision = 0) { const load = useCallback((signal: AbortSignal) => financeApi.movement(kind, id, signal), [kind, id]); return useResource(JSON.stringify([kind, id, revision]), load) }
export function useAccounts(kind: AccountKind, query: AccountQuery, revision = 0, valid = true) {
  const key = JSON.stringify(query), settled = useSettled(query.search ?? '')
  const load = useCallback((signal: AbortSignal) => financeApi.accounts(kind, JSON.parse(key) as AccountQuery, signal), [kind, key])
  return useResource(JSON.stringify([kind, key, revision]), load, settled && valid)
}
export function useAccount(kind: AccountKind, id: string, revision = 0, enabled = true) { const load = useCallback((signal: AbortSignal) => financeApi.account(kind, id, signal), [kind, id]); return useResource(JSON.stringify([kind, id, revision]), load, enabled) }
export function useLinkedService(id: string | null, revision = 0) { const load = useCallback((signal: AbortSignal) => transportApi.get(id!, signal), [id]); return useResource(JSON.stringify([id, revision]), load, !!id) }
export function usePageBounds(page: number, total: number | undefined, setPage: (page: number) => void) {
  const max = Math.max(1, Math.ceil((total ?? 0) / 10))
  useEffect(() => { if (total !== undefined && page > max) setPage(max) }, [page, total, max, setPage])
  return max
}
export function useFinancialWrite() {
  const [busy, setBusy] = useState(false), [error, setError] = useState(''), [uncertain, setUncertain] = useState(false), [conflict, setConflict] = useState(false)
  const pending = useRef(false), blocked = useRef(false)
  async function run<T>(action: () => Promise<T>): Promise<T | undefined> {
    if (pending.current || blocked.current) return undefined
    pending.current = true; setBusy(true); setError(''); setConflict(false)
    try { return await action() }
    catch (failure) {
      setError(messageOf(failure)); setConflict(failure instanceof ApiError && failure.status === 409)
      if (failure instanceof ApiError && (failure.status === 0 || failure.status >= 500)) { blocked.current = true; setUncertain(true) }
      return undefined
    } finally { pending.current = false; setBusy(false) }
  }
  return { busy, error, uncertain, conflict, run, acknowledge: () => { blocked.current = false; setUncertain(false) } }
}
