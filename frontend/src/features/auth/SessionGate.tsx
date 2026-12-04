import { Navigate, Outlet, useLocation } from 'react-router'
import { useAuth } from '../../hooks/useAuth'
import { Brand } from '../../components/Brand'
import { LoadingBlock, Notice } from '../../components/ui'
import { Icon } from '../../components/Icon'
import { Link } from 'react-router'

export function SessionStatus() {
  const auth = useAuth()
  return <main className="session-screen"><div className="session-card"><Brand />
    {auth.status === 'loading' ? <LoadingBlock label="Preparando tu espacio de trabajo…" /> : <>
      <h1>No pudimos comprobar el acceso</h1><Notice>{auth.error}</Notice>
      <button type="button" className="button button-primary" onClick={() => { void auth.refresh() }}><Icon name="refresh" />Volver a intentar</button>
    </>}
  </div></main>
}

export function RequireSession() {
  const { user } = useAuth()
  const location = useLocation()
  return user ? <Outlet /> : <Navigate to="/iniciar-sesion" replace state={{ from: location.pathname }} />
}

export function RequireAdministrator() {
  const { user } = useAuth()
  return user?.roles.includes('Administrator') ? <Outlet /> : <section className="access-denied card"><Icon name="shield" />
    <p className="eyebrow">Acceso restringido</p><h1>Esta sección requiere otro permiso</h1>
    <p>La gestión de usuarios está reservada al administrador del sistema.</p><Link className="button button-primary" to="/inicio">Volver al panel principal</Link>
  </section>
}

export function RequireCatalogAccess() {
  const { user } = useAuth()
  return user?.roles.some((role) => role === 'Administrator' || role === 'Administrative') ? <Outlet /> : <section className="access-denied card"><Icon name="shield" /><h1>Acceso restringido</h1><p>Tu perfil no tiene permiso para gestionar estos catálogos.</p><Link className="button button-primary" to="/inicio">Volver al panel principal</Link></section>
}
