import { useEffect, useState } from 'react'
import { Link, NavLink, Outlet, useLocation } from 'react-router'
import { Brand } from '../components/Brand'
import { Dialog } from '../components/Dialog'
import { Icon } from '../components/Icon'
import { Notice, Spinner } from '../components/ui'
import { useAuth } from '../hooks/useAuth'
import { messageOf } from '../services/api'
import { userRoleLabel } from '../types/security'
import { formatDate, initials } from '../utils/format'
import { catalogDefinitions } from '../features/catalogs/model'
import { financeDefinitions } from '../features/finance/model'
import { reportTabs } from '../features/reports/model'

export default function AppLayout() {
  const auth = useAuth()
  const location = useLocation()
  const [menu, setMenu] = useState(false)
  const [busy, setBusy] = useState(false)
  const [failure, setFailure] = useState<{ path: string; message: string } | null>(null)
  const [now, setNow] = useState(() => new Date())
  const error = failure?.path === location.pathname ? failure.message : ''
  const user = auth.user!
  const administrator = user.roles.includes('Administrator')
  const catalog = Object.values(catalogDefinitions).find((item) => location.pathname === item.base || location.pathname.startsWith(item.base + '/'))
  const financial = Object.values(financeDefinitions).find((item) => location.pathname === item.base || location.pathname.startsWith(item.base + '/'))
  const report = reportTabs.find((item) => location.pathname === item.to)
  const section = report ? 'Reportes / ' + report.label : financial ? 'Finanzas / ' + financial.title + (location.pathname.endsWith('/nuevo') ? ' / Registro' : location.pathname.endsWith('/editar') ? ' / Editar' : location.pathname !== financial.base ? ' / Ficha' : '') : location.pathname === '/servicios' || location.pathname.startsWith('/servicios/') ? 'Servicios' + (location.pathname.endsWith('/nuevo') ? ' / Nuevo servicio' : location.pathname.endsWith('/editar') ? ' / Editar' : location.pathname !== '/servicios' ? ' / Ficha' : '') : catalog ? catalog.title + (location.pathname.endsWith('/nuevo') ? ' / ' + catalog.create : location.pathname.endsWith('/editar') ? ' / Editar' : location.pathname !== catalog.base ? ' / Ficha' : '') : location.pathname.startsWith('/usuarios') ? 'Usuarios' : location.pathname === '/mi-cuenta' ? 'Mi cuenta' : 'Panel principal'
  useEffect(() => {
    document.title = section + ' · Los Sureños Tours'
    document.getElementById('main-content')?.focus({ preventScroll: true })
  }, [location.pathname, section])
  useEffect(() => {
    const timer = window.setInterval(() => setNow(new Date()), 60000)
    return () => window.clearInterval(timer)
  }, [])

  function navigation(close = false) {
    const done = () => { if (close) setMenu(false) }
    return <nav className="app-navigation" aria-label="Navegación principal">
      <p className="nav-label">Espacio de trabajo</p>
      <NavLink to="/inicio" end onClick={done} className={({ isActive }) => 'nav-item ' + (isActive ? 'is-active' : '')}><Icon name="home" />Panel principal</NavLink>
      {administrator && <NavLink to="/usuarios" onClick={done} className={({ isActive }) => 'nav-item ' + (isActive ? 'is-active' : '')}><Icon name="users" />Usuarios<span className="nav-admin-mark" aria-label="Solo administrador"><Icon name="shield" /></span></NavLink>}
      {user.roles.some((role) => role === 'Administrator' || role === 'Administrative') && <>
        <p className="nav-label nav-label-secondary">Operaciones</p>
        {Object.values(catalogDefinitions).map((item) => <NavLink key={item.base} to={item.base} onClick={done} className={({ isActive }) => 'nav-item ' + (isActive ? 'is-active' : '')}><Icon name={item.icon} />{item.title}</NavLink>)}
        <NavLink to="/servicios" onClick={done} className={({ isActive }) => 'nav-item ' + (isActive ? 'is-active' : '')}><Icon name="calendar" />Servicios</NavLink>
        <p className="nav-label nav-label-secondary">Finanzas</p>
        {Object.values(financeDefinitions).map((item) => <NavLink key={item.base} to={item.base} onClick={done} className={({ isActive }) => 'nav-item ' + (isActive ? 'is-active' : '')}><Icon name={item.icon} />{item.title}</NavLink>)}
        <p className="nav-label nav-label-secondary">Análisis</p>
        <NavLink to="/reportes/servicios" onClick={done} className={() => 'nav-item ' + (location.pathname.startsWith('/reportes') ? 'is-active' : '')}><Icon name="folder" />Reportes</NavLink>
      </>}
      <p className="nav-label nav-label-secondary">Personal</p>
      <NavLink to="/mi-cuenta" onClick={done} className={({ isActive }) => 'nav-item ' + (isActive ? 'is-active' : '')}><Icon name="user" />Mi cuenta</NavLink>
    </nav>
  }

  async function logout() {
    setBusy(true)
    setFailure(null)
    try { await auth.logout() }
    catch (error) { setFailure({ path: location.pathname, message: messageOf(error) }) }
    finally { setBusy(false) }
  }

  return <div className="app-shell">
    <a className="skip-link" href="#main-content">Saltar al contenido</a>
    <aside className="sidebar">
      <Link to="/inicio" className="sidebar-brand" aria-label="Los Sureños Tours · Panel principal"><Brand /></Link>
      <div className="workspace-label"><span />Sistema de gestión</div>
      {navigation()}
      <div className="sidebar-bottom">
        <div className="sidebar-security"><Icon name="shield" /><div><strong>Un espacio privado</strong><span>Para el equipo de Los Sureños.</span></div></div>
        <p className="sidebar-country">Hecho para nuestro camino.<br /><span>República Dominicana</span></p>
      </div>
    </aside>
    <div className="app-workspace">
      <header className="topbar">
        <div className="topbar-section"><button className="icon-button mobile-menu-toggle" type="button" aria-label="Abrir menú de navegación" onClick={() => setMenu(true)}><Icon name="menu" /></button>
          <span className="topbar-context">Sistema de gestión</span><span className="breadcrumb-separator">/</span><span>{section}</span>
        </div>
        <div className="topbar-actions"><Link to="/mi-cuenta" className="profile-link" aria-label="Consultar mi cuenta">
          <span className="avatar avatar-small">{initials(user.displayName)}</span><span className="profile-summary"><strong>{user.displayName}</strong><span>{userRoleLabel(user)}</span></span>
        </Link><button className="icon-button logout-button" title="Cerrar todas mis sesiones" aria-label="Cerrar sesión" type="button" disabled={busy} onClick={() => { void logout() }}>{busy ? <Spinner /> : <Icon name="logout" />}</button></div>
      </header>
      <main className="main-content" id="main-content" tabIndex={-1}>
        {(auth.error || error) && <Notice>{error || auth.error}{auth.error && <button type="button" className="text-button" onClick={() => { void auth.refresh() }}>Comprobar de nuevo</button>}</Notice>}
        <Outlet />
      </main>
      <footer className="workspace-footer"><span>Los Sureños Tours · Gestión interna</span><span><Icon name="calendar" />{formatDate(now)}<span className="footer-zone"> · Hora de República Dominicana</span></span></footer>
    </div>
    {menu && <Dialog title="Menú principal" description="Tu espacio de trabajo" busy={false} onClose={() => setMenu(false)}><Brand />{navigation(true)}</Dialog>}
  </div>
}
