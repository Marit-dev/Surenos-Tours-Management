import { useEffect, useState } from 'react'
import { usersApi } from '../services/security'
import { messageOf } from '../services/api'
import type { User } from '../types/security'

export function useUser(id: string | undefined, revision = 0) {
  const key = String(id) + ':' + revision
  const [state, setState] = useState<{ key: string; user: User | null; error: string } | null>(null)
  useEffect(() => {
    if (!id) return
    const controller = new AbortController()
    usersApi.get(id, controller.signal).then((user) => {
      if (!controller.signal.aborted) setState({ key, user, error: '' })
    }).catch((failure: unknown) => {
      if (!controller.signal.aborted) setState({ key, user: null, error: messageOf(failure) })
    })
    return () => controller.abort()
  }, [id, key])
  return {
    user: state?.key === key ? state.user : null,
    loading: !!id && state?.key !== key,
    error: !id ? 'No se encontró el usuario.' : state?.key === key ? state.error : '',
  }
}
