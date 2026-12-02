import { useRef, useState } from 'react'
import type { FormEvent } from 'react'
import { Link, useLocation, useParams } from 'react-router'
import { Dialog } from '../../components/Dialog'
import { Icon } from '../../components/Icon'
import { PasswordField } from '../../components/Fields'
import { LoadingBlock, Notice, PageHeading, Spinner, StatusBadge } from '../../components/ui'
import { useAuth } from '../../hooks/useAuth'
import { useUser } from '../../hooks/useUser'
import { messageOf } from '../../services/api'
import { usersApi } from '../../services/security'
import type { User, UserRole } from '../../types/security'
import { userRoleLabel } from '../../types/security'
import { initials } from '../../utils/format'
import { passwordError } from '../../utils/validation'

type Action = 'role' | 'status' | 'password'

function UserAction({ action, user, onClose, onSaved }: { action: Action; user: User; onClose: () => void; onSaved: (message: string) => void }) {
  const auth = useAuth()
  const ref = useRef<HTMLFormElement>(null)
  const originalRole = user.roles.includes('Administrator') ? 'Administrator' : 'Administrative'
  const [role, setRole] = useState<UserRole>(originalRole)
  const [password, setPassword] = useState('')
  const [confirmation, setConfirmation] = useState('')
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState('')
  const [errors, setErrors] = useState<Record<string, string>>({})
  const verb = user.isActive ? 'Desactivar' : 'Activar'
  const title = action === 'role' ? 'Modificar rol' : action === 'status' ? verb + ' cuenta' : 'Restablecer contraseña'
  const description = action === 'role' ? 'El cambio de rol cerrará las sesiones de esta persona.' :
    action === 'status' ? user.isActive ? 'La persona perderá el acceso. Su historial se conservará.' : 'La persona podrá volver a iniciar sesión con sus credenciales.' :
      'La nueva contraseña reemplazará la anterior y cerrará todas las sesiones de esta persona.'

  async function submit(event: FormEvent) {
    event.preventDefault()
    setError('')
    if (action === 'password') {
      const next = { password: passwordError(password), confirmation: !confirmation || password !== confirmation ? 'Las contraseñas deben coincidir.' : '' }
      setErrors(next)
      if (Object.values(next).some(Boolean)) {
        queueMicrotask(() => ref.current?.querySelector<HTMLElement>('[aria-invalid="true"]')?.focus())
        return
      }
    }
    setBusy(true)
    try {
      if (action === 'role') await usersApi.setRole(user.id, role)
      else if (action === 'status') await usersApi.setStatus(user.id, !user.isActive)
      else await usersApi.resetPassword(user.id, password)
      if (user.id === auth.user?.id) { auth.clearSession('access-changed'); return }
      onSaved(action === 'role' ? 'El rol se actualizó y sus sesiones fueron cerradas.' : action === 'status' ? 'La cuenta se ' + (user.isActive ? 'desactivó' : 'activó') + ' correctamente.' : 'La contraseña se restableció. Entrega la nueva contraseña mediante un canal seguro.')
    } catch (failure) { setError(messageOf(failure)) }
    finally { setBusy(false); setPassword(''); setConfirmation('') }
  }

  return <Dialog title={title} description={description} busy={busy} onClose={onClose}>
    <div className="dialog-person"><span className="avatar">{initials(user.displayName)}</span><div><strong>{user.displayName}</strong><span>{user.email}</span></div></div>
    <form ref={ref} noValidate onSubmit={(event) => { void submit(event) }} className="dialog-form">
      {action === 'role' && <div className="field"><label htmlFor="change-role">Nuevo rol</label><div className="select-control"><select id="change-role" value={role} data-initial-focus onChange={(event) => setRole(event.target.value === 'Administrator' ? 'Administrator' : 'Administrative')} disabled={busy}><option value="Administrative">Personal administrativo</option><option value="Administrator">Administrador</option></select><Icon name="down" /></div><p className="field-hint">El sistema impedirá que el último administrador activo pierda su acceso.</p></div>}
      {action === 'password' && <>
        <PasswordField id="reset-password" label="Nueva contraseña" value={password} onValue={setPassword} error={errors.password} autoComplete="new-password" disabled={busy} data-initial-focus required hint="De 12 a 128 caracteres con mayúscula, minúscula, número y símbolo." />
        <PasswordField id="reset-confirmation" label="Confirmar nueva contraseña" value={confirmation} onValue={setConfirmation} error={errors.confirmation} autoComplete="new-password" disabled={busy} required />
      </>}
      {action === 'status' && user.id === auth.user?.id && <Notice kind="info">Estás modificando tu propia cuenta. Si el cambio se permite, tu sesión se cerrará.</Notice>}
      {error && <Notice>{error}</Notice>}
      <div className="dialog-actions"><button type="button" className="button button-secondary" disabled={busy} onClick={onClose} data-initial-focus={action === 'status' || undefined}>Cancelar</button><button type="submit" className={'button ' + (action === 'status' && user.isActive ? 'button-danger' : 'button-primary')} disabled={busy || (action === 'role' && role === originalRole)}>{busy ? <><Spinner />Guardando…</> : action === 'role' ? 'Guardar rol' : action === 'status' ? verb + ' cuenta' : 'Restablecer contraseña'}</button></div>
    </form>
  </Dialog>
}

export default function UserDetailPage() {
  const { id } = useParams()
  const { user: currentUser } = useAuth()
  const location = useLocation()
  const [revision, setRevision] = useState(0)
  const [action, setAction] = useState<Action | null>(null)
  const [notice, setNotice] = useState(typeof (location.state as { notice?: unknown } | null)?.notice === 'string' ? (location.state as { notice: string }).notice : '')
  const { user, loading, error } = useUser(id, revision)
  if (loading) return <LoadingBlock label="Consultando la ficha del usuario…" />
  if (error || !user) return <><Link className="back-link" to="/usuarios">Volver a usuarios</Link><Notice>{error || 'No se encontró el usuario.'}</Notice><button type="button" className="button button-secondary" onClick={() => setRevision((value) => value + 1)}>Volver a consultar</button></>
  const self = user.id === currentUser?.id
  return <>
    <Link className="back-link" to="/usuarios">Volver a usuarios</Link>
    <PageHeading eyebrow="Administración · Ficha de usuario" title={user.displayName} description="Información y acceso de esta cuenta."
      actions={<Link className="button button-secondary" to={'/usuarios/' + user.id + '/editar'}><Icon name="edit" />Editar datos</Link>} />
    {notice && <Notice kind="success">{notice}</Notice>}
    <div className="detail-layout">
      <section className="card identity-card"><div className="identity-header"><span className="avatar avatar-large">{initials(user.displayName)}</span><h2>{user.displayName}</h2>{self && <span className="count-badge">Tu cuenta</span>}</div>
        <dl className="profile-data"><div><dt>Correo electrónico</dt><dd>{user.email}</dd></div><div><dt>Rol asignado</dt><dd>{userRoleLabel(user)}</dd></div><div><dt>Estado de la cuenta</dt><dd><StatusBadge active={user.isActive} /></dd></div></dl>
      </section>
      <section className="card access-card"><div className="card-heading"><div><h2>Acceso y seguridad</h2><p>Administra los permisos y la disponibilidad de la cuenta.</p></div><Icon name="shield" /></div>
        <div className="access-row"><div><h3>Rol del usuario</h3><p>Define las operaciones que puede realizar.</p></div><button type="button" className="button button-secondary button-small" onClick={() => { setNotice(''); setAction('role') }}>Modificar rol</button></div>
        <div className="access-row"><div><h3>Contraseña</h3><p>{self ? 'Actualiza tu contraseña desde Mi cuenta.' : 'Reemplázala solo cuando la persona lo necesite.'}</p></div>{self ? <Link className="button button-secondary button-small" to="/mi-cuenta">Mi contraseña</Link> : <button type="button" className="button button-secondary button-small" onClick={() => { setNotice(''); setAction('password') }}>Restablecer</button>}</div>
        <div className="access-row"><div><h3>{user.isActive ? 'Desactivar cuenta' : 'Activar cuenta'}</h3><p>{user.isActive ? 'Suspende el acceso y conserva el historial.' : 'Permite que la persona vuelva a ingresar.'}</p></div><button type="button" className={'button button-small ' + (user.isActive ? 'button-danger-outline' : 'button-primary')} onClick={() => { setNotice(''); setAction('status') }}>{user.isActive ? 'Desactivar' : 'Activar'}</button></div>
      </section>
    </div>
    <p className="page-footnote"><Icon name="shield" />Los cambios de seguridad cierran las sesiones existentes y quedan registrados.</p>
    {action && <UserAction action={action} user={user} onClose={() => setAction(null)} onSaved={(message) => { setAction(null); setNotice(message); setRevision((value) => value + 1) }} />}
  </>
}
