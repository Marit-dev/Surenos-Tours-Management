import { Link } from 'react-router'
import { Icon } from '../components/Icon'
import { PageHeading, Spinner } from '../components/ui'
import { useAuth } from '../hooks/useAuth'
import { useUsers } from '../hooks/useUsers'
import { userRoleLabel } from '../types/security'

export default function HomePage() {
  const { user } = useAuth()
  const administrator = user!.roles.includes('Administrator')
  const { data, loading, error } = useUsers(1, 0, administrator)
  return <>
    <PageHeading eyebrow="Panel principal" title={'Hola, ' + (user!.displayName.trim().charAt(0).toLocaleUpperCase('es-DO') + user!.displayName.trim().split(/\s+/)[0]!.slice(1)) + '.'}
      description="Un acceso claro a las herramientas de tu equipo." />
    <section className="welcome-banner">
      <div><p className="eyebrow">Los Sureños Tours</p><h2>La misma esencia.<br /><em>Todo en su lugar.</em></h2><p>Tu espacio de trabajo para una gestión ordenada, segura y cercana.</p></div>
      <div className="welcome-symbol" aria-hidden="true"><Icon name="shield" /><span>Acceso privado</span></div>
    </section>
    <div className="summary-grid">
      <section className="summary-card"><div className="summary-label"><Icon name="shield" />Tu sesión</div><strong>Activa</strong><p>Acceso verificado con el servidor.</p></section>
      <section className="summary-card"><div className="summary-label"><Icon name="user" />Perfil de acceso</div><strong className="summary-role">{userRoleLabel(user!)}</strong><p>Los permisos corresponden a tu cuenta.</p></section>
      {administrator ? <section className="summary-card"><div className="summary-label"><Icon name="users" />Usuarios registrados</div><strong>{loading ? <Spinner /> : error ? 'No disponible' : data?.totalCount ?? '—'}</strong><p>{error ? 'No se pudo consultar el total.' : 'Cuentas registradas en el sistema.'}</p></section> :
        <section className="summary-card"><div className="summary-label"><Icon name="globe" />Zona de presentación</div><strong>República Dominicana</strong><p>Fechas y horarios de Santo Domingo.</p></section>}
    </div>
    <section className="workspace-section"><div className="section-heading"><h2>Tu espacio de trabajo</h2><span className="quiet-label">Herramientas disponibles</span></div>
      <div className="quick-links">
        {administrator && <Link className="quick-link card" to="/usuarios"><div className="quick-link-icon"><Icon name="users" /></div><div><h3>Gestión de usuarios</h3><p>Consulta las cuentas y administra el acceso del equipo.</p><span className="quick-link-action">Gestionar usuarios</span></div></Link>}
        <Link className="quick-link card" to="/mi-cuenta"><div className="quick-link-icon muted"><Icon name="lock" /></div><div><h3>Mi cuenta y seguridad</h3><p>Revisa tu perfil y actualiza tu contraseña cuando lo necesites.</p><span className="quick-link-action">Consultar mi cuenta</span></div></Link>
      </div>
    </section>
    <div className="scope-note"><Icon name="settings" /><p>Están disponibles el acceso, los usuarios, los catálogos administrativos y los servicios de transporte. Las herramientas financieras se incorporarán en próximas fases.</p></div>
  </>
}
