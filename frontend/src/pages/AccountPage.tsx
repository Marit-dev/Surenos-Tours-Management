import { useRef, useState } from 'react'
import type { FormEvent } from 'react'
import { Link } from 'react-router'
import { Icon } from '../components/Icon'
import { PasswordField } from '../components/Fields'
import { Notice, PageHeading, Spinner, StatusBadge } from '../components/ui'
import { useAuth } from '../hooks/useAuth'
import { messageOf } from '../services/api'
import { authApi } from '../services/security'
import { userRoleLabel } from '../types/security'
import { initials } from '../utils/format'
import { passwordError } from '../utils/validation'

export default function AccountPage() {
  const auth = useAuth()
  const user = auth.user!
  const ref = useRef<HTMLFormElement>(null)
  const [currentPassword, setCurrentPassword] = useState('')
  const [newPassword, setNewPassword] = useState('')
  const [confirmation, setConfirmation] = useState('')
  const [errors, setErrors] = useState<Record<string, string>>({})
  const [error, setError] = useState('')
  const [busy, setBusy] = useState(false)

  async function submit(event: FormEvent) {
    event.preventDefault()
    setError('')
    const next = {
      currentPassword: currentPassword ? '' : 'Escribe tu contraseña actual.',
      newPassword: passwordError(newPassword),
      confirmation: !confirmation || confirmation !== newPassword ? 'Las contraseñas deben coincidir.' : '',
    }
    setErrors(next)
    if (Object.values(next).some(Boolean)) {
      queueMicrotask(() => ref.current?.querySelector<HTMLElement>('[aria-invalid="true"]')?.focus())
      return
    }
    setBusy(true)
    try {
      await authApi.changePassword(currentPassword, newPassword)
      auth.clearSession('password-changed')
    } catch (failure) { setError(messageOf(failure)) }
    finally { setBusy(false); setCurrentPassword(''); setNewPassword(''); setConfirmation('') }
  }

  return <>
    <PageHeading eyebrow="Personal" title="Mi cuenta" description="Tu información de acceso y las opciones para mantenerla segura." />
    <div className="account-layout">
      <section className="card identity-card"><div className="identity-header"><span className="avatar avatar-large">{initials(user.displayName)}</span><h2>{user.displayName}</h2><StatusBadge active={user.isActive} /></div>
        <dl className="profile-data"><div><dt>Correo electrónico</dt><dd>{user.email}</dd></div><div><dt>Perfil de acceso</dt><dd>{userRoleLabel(user)}</dd></div></dl>
        {user.roles.includes('Administrator') ? <Link className="button button-secondary identity-edit" to={'/usuarios/' + user.id + '/editar'}>Editar mis datos</Link> : <p className="identity-help">Para modificar tus datos, contacta con el administrador.</p>}
      </section>
      <form ref={ref} className="card password-form" noValidate onSubmit={(event) => { void submit(event) }}>
        <div className="form-section"><div className="form-section-title"><span className="section-icon"><Icon name="lock" /></span><div><h2>Cambiar contraseña</h2><p>Utiliza una contraseña personal que no compartas con nadie.</p></div></div>
          <PasswordField id="current-password" label="Contraseña actual" autoComplete="current-password" value={currentPassword} onValue={setCurrentPassword} error={errors.currentPassword} disabled={busy} required />
          <PasswordField id="new-password" label="Nueva contraseña" autoComplete="new-password" value={newPassword} onValue={setNewPassword} error={errors.newPassword} disabled={busy} required hint="De 12 a 128 caracteres, mayúscula, minúscula, número y símbolo." />
          <PasswordField id="confirm-password" label="Confirmar nueva contraseña" autoComplete="new-password" value={confirmation} onValue={setConfirmation} error={errors.confirmation} disabled={busy} required />
          <Notice kind="info">Al cambiar tu contraseña se cerrarán todas tus sesiones. Deberás iniciar sesión nuevamente.</Notice>
          {error && <Notice>{error}</Notice>}
        </div>
        <div className="form-actions"><button className="button button-primary" type="submit" disabled={busy}>{busy ? <><Spinner />Actualizando…</> : 'Actualizar contraseña'}</button></div>
      </form>
    </div>
  </>
}
