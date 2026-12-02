import { useRef, useState } from 'react'
import type { FormEvent } from 'react'
import { Link, useNavigate, useParams } from 'react-router'
import { Icon } from '../../components/Icon'
import { PasswordField, TextField } from '../../components/Fields'
import { LoadingBlock, Notice, PageHeading, Spinner } from '../../components/ui'
import { useAuth } from '../../hooks/useAuth'
import { useUser } from '../../hooks/useUser'
import { messageOf } from '../../services/api'
import { usersApi } from '../../services/security'
import type { User, UserRole } from '../../types/security'
import { displayNameError, emailError, passwordError } from '../../utils/validation'

function UserForm({ existing }: { existing?: User }) {
  const creating = !existing
  const navigate = useNavigate()
  const auth = useAuth()
  const ref = useRef<HTMLFormElement>(null)
  const [displayName, setDisplayName] = useState(existing?.displayName ?? '')
  const [email, setEmail] = useState(existing?.email ?? '')
  const [role, setRole] = useState<UserRole>('Administrative')
  const [password, setPassword] = useState('')
  const [confirmation, setConfirmation] = useState('')
  const [errors, setErrors] = useState<Record<string, string>>({})
  const [error, setError] = useState('')
  const [busy, setBusy] = useState(false)
  const cancelTo = existing ? '/usuarios/' + existing.id : '/usuarios'

  async function submit(event: FormEvent) {
    event.preventDefault()
    setError('')
    const next: Record<string, string> = { displayName: displayNameError(displayName), email: emailError(email) }
    if (creating) {
      next.password = passwordError(password)
      next.confirmation = password !== confirmation || !confirmation ? 'Las contraseñas deben coincidir.' : ''
    }
    setErrors(next)
    if (Object.values(next).some(Boolean)) {
      queueMicrotask(() => ref.current?.querySelector<HTMLElement>('[aria-invalid="true"]')?.focus())
      return
    }
    setBusy(true)
    try {
      const saved = creating
        ? await usersApi.create({ displayName: displayName.trim(), email: email.trim(), password, role })
        : await usersApi.update(existing.id, { displayName: displayName.trim(), email: email.trim() })
      if (!creating && existing.id === auth.user?.id) { auth.clearSession('access-changed'); return }
      navigate('/usuarios/' + saved.id, { replace: true, state: { notice: creating ? 'El usuario se creó correctamente.' : 'Los datos se actualizaron y se cerraron las sesiones de esta cuenta.' } })
    } catch (failure) { setError(messageOf(failure)) }
    finally { setBusy(false); setPassword(''); setConfirmation('') }
  }

  return <>
    <Link className="back-link" to={cancelTo}>Volver a {creating ? 'usuarios' : 'la ficha del usuario'}</Link>
    <PageHeading eyebrow="Administración · Usuarios" title={creating ? 'Nuevo usuario' : 'Editar usuario'}
      description={creating ? 'Crea una cuenta personal para un integrante de tu equipo.' : 'Actualiza la información básica de esta cuenta.'} />
    <div className="form-layout">
      <form ref={ref} className="card profile-form" noValidate onSubmit={(event) => { void submit(event) }}>
        <div className="form-section"><div className="form-section-title"><span className="section-icon"><Icon name="user" /></span><div><h2>Datos personales</h2><p>Así se identificará esta persona en el sistema.</p></div></div>
          <div className="field-grid">
            <TextField id="user-name" label="Nombre visible" name="displayName" maxLength={200} autoComplete="name" value={displayName} onValue={setDisplayName} error={errors.displayName} disabled={busy} placeholder="Nombre y apellidos" required />
            <TextField id="user-email" label="Correo electrónico" name="email" type="email" autoComplete="off" maxLength={254} value={email} onValue={setEmail} error={errors.email} disabled={busy} placeholder="Correo de la persona" hint="Se utilizará para iniciar sesión." required />
          </div>
        </div>
        {creating ? <>
          <div className="form-section"><div className="form-section-title"><span className="section-icon"><Icon name="shield" /></span><div><h2>Perfil de acceso</h2><p>Asigna los permisos que necesita esta persona.</p></div></div>
            <div className="field"><label htmlFor="user-role">Rol</label><div className="select-control"><select id="user-role" value={role} onChange={(event) => setRole(event.target.value === 'Administrator' ? 'Administrator' : 'Administrative')} disabled={busy}><option value="Administrative">Personal administrativo</option><option value="Administrator">Administrador</option></select><Icon name="down" /></div>
              <p className="field-hint">{role === 'Administrator' ? 'Puede gestionar usuarios y realizar las operaciones reservadas al administrador.' : 'Acceso al trabajo administrativo, operativo y financiero según los módulos disponibles.'}</p>
            </div>
          </div>
          <div className="form-section"><div className="form-section-title"><span className="section-icon"><Icon name="lock" /></span><div><h2>Contraseña inicial</h2><p>Entrégala a la persona mediante un canal seguro.</p></div></div>
            <div className="field-grid"><PasswordField id="user-password" label="Contraseña" autoComplete="new-password" value={password} onValue={setPassword} error={errors.password} disabled={busy} required hint="De 12 a 128 caracteres, mayúscula, minúscula, número y símbolo." />
              <PasswordField id="user-confirmation" label="Confirmar contraseña" autoComplete="new-password" value={confirmation} onValue={setConfirmation} error={errors.confirmation} disabled={busy} required /></div>
          </div>
        </> : <div className="form-section"><Notice kind="info">Guardar estos datos cerrará las sesiones de esta cuenta. La persona deberá volver a iniciar sesión con su correo actualizado.</Notice></div>}
        {error && <div className="form-error"><Notice>{error}</Notice></div>}
        <div className="form-actions"><Link className={'button button-secondary ' + (busy ? 'is-disabled' : '')} to={cancelTo} aria-disabled={busy} onClick={(event) => { if (busy) event.preventDefault() }}>Cancelar</Link><button className="button button-primary" type="submit" disabled={busy}>{busy ? <><Spinner />Guardando…</> : creating ? 'Crear usuario' : 'Guardar cambios'}</button></div>
      </form>
      <aside className="form-guidance"><div className="guidance-icon"><Icon name="shield" /></div><h2>Un acceso por persona</h2><p>Las cuentas son personales. Cada integrante debe utilizar su propio correo y contraseña.</p>
        <div className="guidance-divider" /><h3>Permisos claros</h3><p>El rol determina las acciones disponibles. Puedes revisar o modificar el acceso desde la ficha del usuario.</p><h3>Historial protegido</h3><p>Las cuentas se desactivan sin eliminar sus registros históricos.</p>
      </aside>
    </div>
  </>
}

export default function UserFormPage() {
  const { id } = useParams()
  const result = useUser(id)
  if (!id) return <UserForm key="new" />
  if (result.loading) return <LoadingBlock label="Cargando los datos del usuario…" />
  if (result.error || !result.user) return <><Link className="back-link" to="/usuarios">Volver a usuarios</Link><Notice>{result.error || 'No se encontró el usuario.'}</Notice></>
  return <UserForm key={id} existing={result.user} />
}
