import { useEffect, useRef, useState } from 'react'
import type { FormEvent } from 'react'
import { Navigate, useLocation } from 'react-router'
import { Brand } from '../components/Brand'
import { Icon } from '../components/Icon'
import { PasswordField, TextField } from '../components/Fields'
import { Notice, Spinner } from '../components/ui'
import { useAuth } from '../hooks/useAuth'
import { messageOf } from '../services/api'
import { emailError } from '../utils/validation'
import LoginPublicAccess from './LoginPublicAccess'

const reasonMessages = {
  expired: 'Tu sesión ya no está disponible. Inicia sesión nuevamente para continuar.',
  'signed-out': 'Cerraste la sesión correctamente.',
  'password-changed': 'Tu contraseña se actualizó. Inicia sesión con la nueva contraseña.',
  'access-changed': 'Se actualizó el acceso de tu cuenta. Inicia sesión nuevamente.',
}

export default function LoginPage() {
  const auth = useAuth()
  const location = useLocation()
  const [email, setEmail] = useState('')
  const [password, setPassword] = useState('')
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState('')
  const [errors, setErrors] = useState<Record<string, string>>({})
  const form = useRef<HTMLFormElement>(null)
  useEffect(() => { document.title = 'Iniciar sesión · Los Sureños Tours' }, [])

  const from: unknown = (location.state as { from?: unknown } | null)?.from
  const destination = typeof from === 'string' && /^\/(inicio|mi-cuenta|(?:usuarios|clientes|conductores|vehiculos|servicios|ingresos|gastos|cuentas-por-cobrar|cuentas-por-pagar|categorias-gastos)(?:\/[a-zA-Z0-9-]+(?:\/editar)?)?)$/.test(from) ? from : '/inicio'
  if (auth.user) return <Navigate to={destination} replace />

  async function submit(event: FormEvent) {
    event.preventDefault()
    const next = { email: emailError(email), password: !password ? 'Escribe tu contraseña.' : password.length > 128 ? 'La contraseña supera la longitud permitida.' : '' }
    setErrors(next)
    setError('')
    if (Object.values(next).some(Boolean)) {
      queueMicrotask(() => form.current?.querySelector<HTMLElement>('[aria-invalid="true"]')?.focus())
      return
    }
    setBusy(true)
    try { await auth.login(email, password) }
    catch (failure) { setError(messageOf(failure)) }
    finally { setBusy(false); setPassword('') }
  }

  return <main className="login-page">
    <section className="login-story" aria-label="Los Sureños Tours">
      <Brand />
      <div className="login-story-copy"><p className="eyebrow"><span className="accent-line" />Tu equipo, un mismo camino</p>
        <h1>{'Una gestión '}<br />{'más '}<em>clara.</em><br />Un mejor viaje.</h1>
        <p>El espacio de trabajo privado de Los Sureños Tours. Cada acceso, cada persona y cada tarea, en su lugar.</p>
      </div>
      <div className="login-story-footer"><span className="story-mark"><Icon name="globe" /></span><div><strong>República Dominicana</strong><span>La misma esencia. Una nueva forma de trabajar.</span></div></div>
    </section>
    <section className="login-access" aria-labelledby="login-heading">
      <div className="login-form-wrap">
        <div className="login-lock"><Icon name="lock" /></div>
        <p className="eyebrow">Acceso al sistema</p><h2 id="login-heading">Bienvenido de nuevo</h2>
        <p className="login-intro">Ingresa con tu cuenta para continuar.</p>
        {auth.reason && <Notice kind={auth.reason === 'expired' ? 'info' : 'success'}>{reasonMessages[auth.reason]}</Notice>}
        <form ref={form} noValidate onSubmit={(event) => { void submit(event) }} className="login-form">
          <TextField id="login-email" name="email" label="Correo electrónico" type="email" autoComplete="username" maxLength={254}
            value={email} onValue={setEmail} placeholder="tu.correo@empresa.com" error={errors.email} disabled={busy} required />
          <PasswordField id="login-password" name="password" label="Contraseña" autoComplete="current-password"
            value={password} onValue={setPassword} placeholder="Tu contraseña" error={errors.password} disabled={busy} required />
          {error && <Notice>{error}</Notice>}
          <button className="button button-primary login-submit" type="submit" disabled={busy}>{busy ? <><Spinner />Verificando acceso…</> : 'Iniciar sesión'}</button>
        </form>
        <LoginPublicAccess busy={busy} onUse={(demoEmail, demoPassword) => { setEmail(demoEmail); setPassword(demoPassword); setErrors({}); setError(''); form.current?.querySelector<HTMLButtonElement>('[type="submit"]')?.focus() }} />
        <p className="login-help">¿Necesitas acceso? Consulta con el administrador.</p>
        <div className="login-privacy"><Icon name="shield" /><p>Tu acceso es personal.<br />Nunca compartas tu contraseña.</p></div>
      </div>
      <p className="login-access-footer">LOS SUREÑOS TOURS <span>·</span> Sistema de gestión</p>
    </section>
  </main>
}
