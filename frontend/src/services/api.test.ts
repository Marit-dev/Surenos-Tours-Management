import { describe, expect, it, vi } from 'vitest'
import { ApiError, createApiClient } from './api'

const json = (body: unknown, status = 200) => new Response(JSON.stringify(body), { status, headers: { 'Content-Type': 'application/json' } })

describe('cliente de API del mismo origen', () => {
  it('envía cookies del mismo origen sin encabezados de credenciales ni CSRF en lecturas', async () => {
    const fetcher = vi.fn<typeof fetch>().mockResolvedValue(json({ available: true }))
    const client = createApiClient('/api', fetcher)
    await expect(client.request('/auth/me')).resolves.toEqual({ available: true })
    expect(fetcher).toHaveBeenCalledWith('/api/auth/me', expect.objectContaining({
      credentials: 'same-origin', cache: 'no-store', method: 'GET',
      headers: { Accept: 'application/json' },
    }))
  })

  it('obtiene CSRF antes de una mutación y solo mantiene el token de solicitud en memoria', async () => {
    const requestToken = crypto.randomUUID()
    const secretInput = crypto.randomUUID()
    const fetcher = vi.fn<typeof fetch>()
      .mockResolvedValueOnce(json({ token: requestToken, headerName: 'X-CSRF-TOKEN' }))
      .mockResolvedValueOnce(new Response(null, { status: 204 }))
    const client = createApiClient('/api', fetcher)
    await client.request('/auth/login', { method: 'POST', body: { password: secretInput }, notifyUnauthorized: false })
    expect(fetcher).toHaveBeenNthCalledWith(1, '/api/auth/csrf', expect.objectContaining({ method: 'GET' }))
    expect(fetcher).toHaveBeenNthCalledWith(2, '/api/auth/login', expect.objectContaining({
      method: 'POST', credentials: 'same-origin',
      headers: { Accept: 'application/json', 'Content-Type': 'application/json', 'X-CSRF-TOKEN': requestToken },
      body: JSON.stringify({ password: secretInput }),
    }))
  })

  it('no reintenta automáticamente una mutación rechazada por CSRF y renueva antes del siguiente intento explícito', async () => {
    const firstToken = crypto.randomUUID()
    const secondToken = crypto.randomUUID()
    const fetcher = vi.fn<typeof fetch>()
      .mockResolvedValueOnce(json({ token: firstToken, headerName: 'X-CSRF-TOKEN' }))
      .mockResolvedValueOnce(json({ code: 'csrf_invalid' }, 403))
      .mockResolvedValueOnce(json({ token: secondToken, headerName: 'X-CSRF-TOKEN' }))
      .mockResolvedValueOnce(new Response(null, { status: 204 }))
    const client = createApiClient('/api', fetcher)
    await expect(client.request('/users/example/status', { method: 'PATCH', body: { isActive: false } })).rejects.toMatchObject({ status: 403, code: 'csrf_invalid' })
    expect(fetcher).toHaveBeenCalledTimes(2)
    await client.request('/users/example/status', { method: 'PATCH', body: { isActive: false } })
    expect(fetcher).toHaveBeenCalledTimes(4)
    expect(fetcher.mock.calls[3]?.[1]?.headers).toMatchObject({ 'X-CSRF-TOKEN': secondToken })
  })

  it('invalida CSRF al cambiar de identidad', async () => {
    const fetcher = vi.fn<typeof fetch>()
      .mockResolvedValueOnce(json({ token: crypto.randomUUID(), headerName: 'X-CSRF-TOKEN' }))
      .mockResolvedValueOnce(new Response(null, { status: 204 }))
      .mockResolvedValueOnce(json({ token: crypto.randomUUID(), headerName: 'X-CSRF-TOKEN' }))
      .mockResolvedValueOnce(new Response(null, { status: 204 }))
    const client = createApiClient('/api', fetcher)
    await client.request('/auth/login', { method: 'POST' })
    client.invalidateCsrf()
    await client.request('/auth/logout', { method: 'POST' })
    expect(fetcher.mock.calls.filter(([path]) => path === '/api/auth/csrf')).toHaveLength(2)
  })

  it('notifica la pérdida de sesión sin confundirla con un login inválido', async () => {
    const fetcher = vi.fn<typeof fetch>()
      .mockResolvedValueOnce(json({ code: 'invalid_credentials' }, 401))
      .mockResolvedValueOnce(json({ code: 'invalid_credentials' }, 401))
    const client = createApiClient('/api', fetcher)
    const listener = vi.fn()
    const unsubscribe = client.onUnauthorized(listener)
    await expect(client.request('/auth/me', { notifyUnauthorized: false })).rejects.toBeInstanceOf(ApiError)
    expect(listener).not.toHaveBeenCalled()
    await expect(client.request('/users')).rejects.toBeInstanceOf(ApiError)
    expect(listener).toHaveBeenCalledTimes(1)
    unsubscribe()
  })

  it('conserva la sesión ante errores de conexión y no muestra contenido bruto del servidor', async () => {
    const listener = vi.fn()
    const fetcher = vi.fn<typeof fetch>().mockRejectedValueOnce(new TypeError('network')).mockResolvedValueOnce(new Response('<html>internal-details</html>', { status: 502 }))
    const client = createApiClient('/api', fetcher)
    client.onUnauthorized(listener)
    await expect(client.request('/users')).rejects.toMatchObject({ status: 0, code: 'network_error' })
    await expect(client.request('/users')).rejects.not.toThrow('internal-details')
    expect(listener).not.toHaveBeenCalled()
  })

  it('propaga una cancelación sin presentarla como fallo de conexión', async () => {
    const error = new DOMException('Cancelled', 'AbortError')
    const client = createApiClient('/api', vi.fn<typeof fetch>().mockRejectedValue(error))
    await expect(client.request('/users')).rejects.toBe(error)
  })

  it('rechaza una base de API de otro origen y tokens CSRF con contrato inesperado', async () => {
    expect(() => createApiClient('https://other.example.test/api')).toThrow('mismo origen')
    const fetcher = vi.fn<typeof fetch>().mockResolvedValue(json({ token: crypto.randomUUID(), headerName: 'Other' }))
    const client = createApiClient('/api', fetcher)
    await expect(client.request('/auth/logout', { method: 'POST' })).rejects.toMatchObject({ code: 'invalid_response' })
    expect(fetcher).toHaveBeenCalledTimes(1)
  })
})
