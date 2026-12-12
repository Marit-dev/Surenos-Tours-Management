import type { Problem } from '../types/security'

const messages: Record<string, string> = {
  demo_account_protected: 'La cuenta compartida de demostración está protegida. Solicita los cambios al operador.',
  category_not_found: 'No se encontró la categoría solicitada.',
  movement_not_found: 'No se encontró el movimiento solicitado.',
  account_not_found: 'No se encontró la cuenta solicitada.',
  financial_not_found: 'No se encontró el registro financiero solicitado.',
  inactive_category: 'La categoría dejó de estar activa o no existe. Selecciona una categoría activa.',
  cancelled_service: 'El servicio está cancelado. No se pueden registrar operaciones financieras nuevas.',
  use_receivable: 'Registra los cobros del servicio desde su cuenta por cobrar.',
  advance_requires_confirmation: 'Confirma el servicio antes de registrar un anticipo desde su cuenta por cobrar.',
  currency_mismatch: 'El movimiento debe conservar la moneda de la cuenta.',
  overpayment: 'El importe supera el saldo actual. Consulta la cuenta antes de registrar otro abono.',
  voided_account: 'La cuenta está anulada y no admite nuevos abonos.',
  active_movements: 'La cuenta tiene movimientos vigentes y no puede anularse.',
  receivable_lifecycle: 'La cuenta por cobrar se anula coordinadamente con la cancelación del servicio.',
  financial_concurrency_conflict: 'La información financiera cambió. Consulta el saldo y la versión actuales antes de continuar.',
  financial_uniqueness_conflict: 'Existe un conflicto con otro registro financiero. Comprueba el historial antes de volver a registrar.',
  invalid_itinerary: 'Revisa los trayectos, lugares y el orden de los horarios de ida y regreso.',
  invalid_version: 'No se dispone de una versión válida del servicio. Consulta su ficha de nuevo.',
  service_not_found: 'No se encontró el servicio solicitado.',
  leg_not_found: 'El trayecto no pertenece al itinerario actual del servicio.',
  inactive_customer: 'El cliente no existe o dejó de estar activo. Selecciona un cliente activo.',
  inactive_driver: 'El conductor no existe o dejó de estar activo. Consulta la disponibilidad y revisa la asignación.',
  inactive_vehicle: 'El vehículo no existe o dejó de estar activo. Consulta la disponibilidad y revisa la asignación.',
  insufficient_capacity: 'El vehículo no tiene capacidad suficiente para los pasajeros del servicio.',
  incomplete_assignment: 'Asigna conductor y vehículo a todos los trayectos antes de confirmar.',
  resource_unavailable: 'Otro servicio reservó el conductor o vehículo para ese horario. Consulta la disponibilidad y revisa la asignación.',
  service_concurrency_conflict: 'Otro usuario modificó este servicio. Consulta la versión actual antes de continuar; tus cambios no se enviarán automáticamente.',
  invalid_service_state: 'La operación no está permitida en el estado actual. Consulta de nuevo la ficha del servicio.',
  financial_activity: 'Existen movimientos u obligaciones financieras vigentes que impiden cancelar este servicio. Deben revisarse antes de continuar.',
  financial_integrity: 'La cuenta por cobrar no es consistente con el servicio. Solicita una revisión antes de cancelar.',
  service_uniqueness_conflict: 'El registro entra en conflicto con otro servicio o cuenta. Consulta el listado antes de volver a enviar.',
  vehicle_capacity_in_use: 'No se puede reducir la capacidad por debajo de los pasajeros de sus asignaciones abiertas.',
  duplicate_license_plate: 'La placa ya está registrada. Utiliza una placa diferente.',
  catalog_in_use: 'No se puede desactivar el registro porque tiene servicios o trayectos abiertos. Conserva su estado y revisa las operaciones asociadas.',
  catalog_not_found: 'No se encontró el registro solicitado.',
  catalog_concurrency_conflict: 'El registro cambió durante la operación. Vuelve a consultar sus datos.',
  invalid_credentials: 'No fue posible iniciar sesión. Revisa tus credenciales o consulta con el administrador.',
  csrf_invalid: 'El formulario perdió su validez. Vuelve a enviarlo para renovar la protección de seguridad.',
  last_administrator: 'Debe permanecer al menos un administrador activo. Esta cuenta no puede perder ese acceso.',
  security_conflict: 'El correo ya está registrado o el registro cambió. Revisa los datos y vuelve a intentarlo.',
  concurrency_conflict: 'El registro cambió mientras trabajabas. Actualiza los datos antes de continuar.',
  forbidden: 'Tu perfil no tiene permiso para realizar esta operación.',
  user_not_found: 'No se encontró el usuario solicitado.',
  invalid_role: 'Selecciona uno de los roles disponibles.',
  validation_failed: 'Revisa los campos del formulario.',
  identity_validation_failed: 'La operación no cumple las reglas de seguridad. Revisa los datos.',
  invalid_pagination: 'La página solicitada no es válida.',
  roles_not_initialized: 'Los roles aún no están disponibles. Contacta con el administrador.',
  database_unavailable: 'El servicio no está disponible temporalmente. Inténtalo más tarde.',
}

function errorMessage(status: number, problem: Problem) {
  const identity = Array.isArray(problem.errors?.identity) ? problem.errors.identity.filter((code) => typeof code === 'string') : []
  if (identity.includes('PasswordMismatch')) return 'La contraseña actual no es correcta.'
  if (identity.some((code) => code.startsWith('Password'))) {
    return 'La contraseña debe tener entre 12 y 128 caracteres, mayúscula, minúscula, número, símbolo y al menos cuatro caracteres distintos.'
  }
  if (problem.code && messages[problem.code]) return messages[problem.code]
  if (status === 401) return 'Tu sesión ya no está disponible. Inicia sesión nuevamente.'
  if (status === 403) return 'Tu perfil no tiene permiso para acceder a esta información.'
  if (status === 404) return 'No se encontró la información solicitada.'
  if (status === 429) return 'Se alcanzó el límite de intentos. Espera un minuto antes de volver a intentarlo.'
  if (status >= 500) return 'No fue posible completar la operación. Inténtalo más tarde.'
  return 'No fue posible completar la solicitud. Revisa los datos e inténtalo nuevamente.'
}

export class ApiError extends Error {
  readonly fields: string[]
  readonly status: number
  readonly code: string

  constructor(status: number, code: string, message: string, fields: string[] = []) {
    super(message)
    this.name = 'ApiError'
    this.status = status
    this.code = code
    this.fields = fields
  }
}

interface RequestOptions {
  method?: 'GET' | 'POST' | 'PUT' | 'PATCH'
  body?: unknown
  signal?: AbortSignal
  notifyUnauthorized?: boolean
}

// Cookies stay HttpOnly. The request token, not a session credential, exists only in this closure.
export function createApiClient(baseUrl = '/api', fetcher: typeof fetch = globalThis.fetch.bind(globalThis)) {
  if (!/^\/(?!\/)[a-zA-Z0-9/_-]*$/.test(baseUrl)) {
    throw new Error('La dirección de la API debe ser una ruta del mismo origen.')
  }
  const root = baseUrl.replace(/\/$/, '')
  const listeners = new Set<() => void>()
  let token: string | undefined
  let loadingToken: Promise<string> | undefined
  let generation = 0

  function invalidateCsrf() {
    generation += 1
    token = undefined
    loadingToken = undefined
  }

  async function send<T>(path: string, options: RequestOptions = {}, csrfToken?: string): Promise<T> {
    const headers: Record<string, string> = { Accept: 'application/json' }
    if (options.body !== undefined) headers['Content-Type'] = 'application/json'
    if (csrfToken) headers['X-CSRF-TOKEN'] = csrfToken
    let response: Response
    try {
      response = await fetcher(root + path, {
        method: options.method ?? 'GET',
        credentials: 'same-origin',
        cache: 'no-store',
        headers,
        ...(options.signal ? { signal: options.signal } : {}),
        ...(options.body !== undefined ? { body: JSON.stringify(options.body) } : {}),
      })
    } catch (error) {
      if (error instanceof Error && error.name === 'AbortError') throw error
      throw new ApiError(0, 'network_error', 'No se pudo conectar con el servidor. Comprueba la conexión e inténtalo nuevamente.')
    }
    if (!response.ok) {
      let problem: Problem = {}
      try {
        const parsed: unknown = await response.json()
        if (parsed && typeof parsed === 'object') problem = parsed as Problem
      } catch { /* Never show HTML or raw server content. */ }
      if (response.status === 403 && problem.code === 'csrf_invalid') invalidateCsrf()
      if (response.status === 401 && options.notifyUnauthorized !== false) {
        invalidateCsrf()
        listeners.forEach((listener) => listener())
      }
      throw new ApiError(response.status, problem.code ?? 'request_failed', errorMessage(response.status, problem), problem.errors && typeof problem.errors === 'object' ? Object.keys(problem.errors) : [])
    }
    if (response.status === 204) return undefined as T
    try {
      return await response.json() as T
    } catch {
      throw new ApiError(0, 'invalid_response', 'El servidor devolvió una respuesta inesperada. Inténtalo nuevamente.')
    }
  }

  async function csrf() {
    if (token) return token
    if (loadingToken) return loadingToken
    const version = generation
    const pending = send<{ token: string; headerName: string }>('/auth/csrf', { notifyUnauthorized: false })
      .then((result) => {
        if (!result.token || result.headerName !== 'X-CSRF-TOKEN') {
          throw new ApiError(0, 'invalid_response', 'No fue posible preparar el formulario seguro.')
        }
        if (version === generation) token = result.token
        return result.token
      })
      .finally(() => { if (loadingToken === pending) loadingToken = undefined })
    loadingToken = pending
    return pending
  }

  return {
    async request<T>(path: string, options: RequestOptions = {}) {
      const unsafe = options.method && options.method !== 'GET'
      return send<T>(path, options, unsafe ? await csrf() : undefined)
    },
    invalidateCsrf,
    onUnauthorized(listener: () => void) {
      listeners.add(listener)
      return () => { listeners.delete(listener) }
    },
  }
}

export const api = createApiClient(import.meta.env.VITE_API_BASE_URL || '/api')

export function messageOf(error: unknown) {
  return error instanceof ApiError ? error.message : 'Ocurrió un error inesperado. Vuelve a intentarlo.'
}
