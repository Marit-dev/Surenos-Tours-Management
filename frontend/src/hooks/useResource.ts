import { useEffect, useState } from 'react'
import { messageOf } from '../services/api'

export function useResource<T>(key: string, load: (signal: AbortSignal) => Promise<T>, enabled = true) {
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

export function useSettled(value: string, delay = 300) {
  const [settled, setSettled] = useState(value)
  useEffect(() => { const timer = window.setTimeout(() => setSettled(value), delay); return () => window.clearTimeout(timer) }, [value, delay])
  return settled === value
}
