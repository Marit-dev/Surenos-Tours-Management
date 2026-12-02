import { useCallback, useEffect, useRef, useState } from 'react'
import type { ReactNode } from 'react'
import { api, ApiError, messageOf } from '../../services/api'
import { authApi } from '../../services/security'
import type { User } from '../../types/security'

import { AuthContext } from './auth-context'
import type { AuthState, SessionReason } from './auth-context'

export function AuthProvider({ children }: { children: ReactNode }) {
  const [user, setUser] = useState<User | null>(null)
  const [status, setStatus] = useState<AuthState['status']>('loading')
  const [error, setError] = useState('')
  const [reason, setReason] = useState<SessionReason | null>(null)
  const userRef = useRef<User | null>(null)
  const epoch = useRef(0)
  const inFlight = useRef<Promise<void> | null>(null)

  const clearSession = useCallback((why: SessionReason) => {
    epoch.current += 1
    userRef.current = null
    setUser(null)
    setStatus('anonymous')
    setError('')
    setReason(why)
    api.invalidateCsrf()
  }, [])

  const refresh = useCallback(async () => {
    if (inFlight.current) return inFlight.current
    const version = epoch.current
    const pending = authApi.current().then((current) => {
      if (version !== epoch.current) return
      if (!current.isActive) { clearSession('expired'); return }
      userRef.current = current
      setUser(current)
      setStatus('authenticated')
      setError('')
    }).catch((failure: unknown) => {
      if (version !== epoch.current) return
      if (failure instanceof ApiError && failure.status === 401) {
        if (userRef.current) clearSession('expired')
        else { setUser(null); setStatus('anonymous'); setError('') }
      } else {
        setError(messageOf(failure))
        if (!userRef.current) setStatus('error')
      }
    }).finally(() => { if (inFlight.current === pending) inFlight.current = null })
    inFlight.current = pending
    return pending
  }, [clearSession])

  useEffect(() => {
    const unsubscribe = api.onUnauthorized(() => clearSession('expired'))
    void refresh()
    const onFocus = () => { void refresh() }
    const onVisible = () => { if (document.visibilityState === 'visible') void refresh() }
    window.addEventListener('focus', onFocus)
    document.addEventListener('visibilitychange', onVisible)
    return () => {
      unsubscribe()
      window.removeEventListener('focus', onFocus)
      document.removeEventListener('visibilitychange', onVisible)
    }
  }, [clearSession, refresh])

  const login = useCallback(async (email: string, password: string) => {
    const version = ++epoch.current
    const current = await authApi.login(email.trim(), password)
    if (version !== epoch.current) return
    api.invalidateCsrf()
    userRef.current = current
    setUser(current)
    setStatus('authenticated')
    setError('')
    setReason(null)
  }, [])

  const logout = useCallback(async () => {
    epoch.current += 1
    await authApi.logout()
    clearSession('signed-out')
  }, [clearSession])

  return <AuthContext.Provider value={{ user, status, error, reason, refresh, login, logout, clearSession }}>{children}</AuthContext.Provider>
}
