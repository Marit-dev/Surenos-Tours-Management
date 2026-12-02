import { useEffect, useState } from 'react'
import { usersApi } from '../services/security'
import { messageOf } from '../services/api'
import type { UserPage } from '../types/security'

export function useUsers(page: number, revision = 0, enabled = true, search = '', status = 'all') {
  const key = JSON.stringify([page, revision, search, status])
  const [state, setState] = useState<{ key: string; data: UserPage | null; error: string } | null>(null)
  useEffect(() => {
    if (!enabled) return
    const controller = new AbortController()
    usersApi.list(page, controller.signal, search, status).then((data) => {
      if (!controller.signal.aborted) setState({ key, data, error: '' })
    }).catch((failure: unknown) => {
      if (!controller.signal.aborted) setState({ key, data: null, error: messageOf(failure) })
    })
    return () => controller.abort()
  }, [page, key, enabled, search, status])
  return {
    data: enabled && state?.key === key ? state.data : null,
    loading: enabled && state?.key !== key,
    error: enabled && state?.key === key ? state.error : '',
  }
}
