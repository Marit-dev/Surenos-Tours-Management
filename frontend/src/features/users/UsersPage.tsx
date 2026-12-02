import { useState } from 'react'
import { Link, useSearchParams } from 'react-router'
import { Icon } from '../../components/Icon'
import { EmptyState, LoadingBlock, Notice, PageHeading, StatusBadge } from '../../components/ui'
import { useUsers } from '../../hooks/useUsers'
import { useAuth } from '../../hooks/useAuth'
import { userRoleLabel } from '../../types/security'
import { initials } from '../../utils/format'

export default function UsersPage() {
  const { user: currentUser } = useAuth()
  const [parameters, setParameters] = useSearchParams()
  const requested = Number(parameters.get('pagina') || 1)
  const page = Number.isInteger(requested) && requested > 0 && requested <= 100000 ? requested : 1
  const [revision, setRevision] = useState(0)
  const search = parameters.get('buscar') ?? ''
  const status = ['active', 'inactive'].includes(parameters.get('estado') ?? '') ? parameters.get('estado')! : 'all'
  const { data, loading, error } = useUsers(page, revision, true, search, status)
  const visible = data?.items ?? []
  function setFilter(name: string, value: string) {
    setParameters((current) => { const next = new URLSearchParams(current); next.set(name, value); next.set('pagina', '1'); return next }, { replace: true })
  }
  function setPage(value: number) {
    setParameters((current) => { const next = new URLSearchParams(current); next.set('pagina', String(value)); return next })
  }
  const maxPage = Math.max(1, Math.ceil((data?.totalCount ?? 0) / 10))

  return <>
    <PageHeading eyebrow="Administración" title="Usuarios" description="Las personas que dan vida a tu equipo. Administra sus cuentas y permisos."
      actions={<Link className="button button-primary" to="/usuarios/nuevo"><Icon name="plus" />Nuevo usuario</Link>} />
    <section className="card users-card" aria-labelledby="users-table-heading">
      <div className="card-heading"><div><h2 id="users-table-heading">Equipo con acceso</h2><p>Consulta y gestiona las cuentas del sistema.</p></div><span className="count-badge">{data ? data.totalCount + (data.totalCount === 1 ? ' usuario' : ' usuarios') : 'Consultando…'}</span></div>
      <div className="table-toolbar">
        <div className="search-control"><Icon name="search" /><label className="sr-only" htmlFor="users-search">Buscar nombre o correo</label><input id="users-search" type="search" value={search} onChange={(event) => setFilter('buscar', event.target.value)} maxLength={254} placeholder="Buscar nombre o correo…" /></div>
        <div className="select-control filter-control"><label className="sr-only" htmlFor="users-status">Filtrar por estado</label><select id="users-status" value={status} onChange={(event) => setFilter('estado', event.target.value)}><option value="all">Todos los estados</option><option value="active">Activos</option><option value="inactive">Inactivos</option></select><Icon name="down" /></div>
      </div>
      {loading ? <LoadingBlock label="Consultando las cuentas del equipo…" /> : error ? <div className="card-error"><Notice>{error}</Notice><button type="button" className="button button-secondary" onClick={() => setRevision((value) => value + 1)}><Icon name="refresh" />Volver a consultar</button></div> :
        visible.length === 0 ? <EmptyState title={data?.totalCount === 0 && !search && status === 'all' ? 'Aún no hay usuarios registrados' : 'No encontramos coincidencias'} description={data?.totalCount === 0 && !search && status === 'all' ? 'Las cuentas que registres aparecerán en este listado.' : 'Prueba con otro nombre o correo. Los filtros se aplican a todos los usuarios.'}>
          {(search || status !== 'all') && <button className="button button-secondary" type="button" onClick={() => { setParameters({}) }}>Limpiar filtros</button>}
          {page > maxPage && <button className="button button-secondary" type="button" onClick={() => setPage(1)}>Volver a la primera página</button>}
        </EmptyState> : <div className="table-scroll" role="region" aria-label="Listado de usuarios" tabIndex={0}>
          <table><caption className="sr-only">Usuarios registrados, roles, estado y acciones</caption><thead><tr><th scope="col">Nombre</th><th scope="col">Correo electrónico</th><th scope="col">Rol</th><th scope="col">Estado</th><th scope="col"><span className="sr-only">Acciones</span></th></tr></thead>
            <tbody>{visible.map((user) => <tr key={user.id}>
              <td><div className="person-cell"><span className="avatar">{initials(user.displayName)}</span><div><strong>{user.displayName}</strong>{user.id === currentUser?.id && <span className="current-user-label">Tu cuenta</span>}</div></div></td>
              <td className="email-cell">{user.email}</td><td><span className="role-label">{userRoleLabel(user)}</span></td><td><StatusBadge active={user.isActive} /></td>
              <td><div className="row-actions"><Link to={'/usuarios/' + user.id} className="row-action" aria-label={'Ver a ' + user.displayName}><Icon name="eye" />Ver</Link><Link to={'/usuarios/' + user.id + '/editar'} className="icon-button" aria-label={'Editar a ' + user.displayName} title="Editar usuario"><Icon name="edit" /></Link></div></td>
            </tr>)}</tbody>
          </table>
        </div>}
      <div className="table-footer"><p>{data ? visible.length + ' en esta página · ' + data.totalCount + (data.totalCount === 1 ? ' coincidencia' : ' coincidencias') : 'Los datos se consultan directamente al servidor.'}</p>
        <nav className="pagination" aria-label="Páginas de usuarios"><button className="button button-secondary button-small" type="button" disabled={loading || page <= 1} onClick={() => setPage(page - 1)}>Anterior</button><span>Página {page} de {maxPage}</span><button className="button button-secondary button-small" type="button" disabled={loading || page >= maxPage} onClick={() => setPage(page + 1)}>Siguiente</button></nav>
      </div>
    </section>
    <p className="page-footnote"><Icon name="shield" />Los cambios de acceso están reservados al administrador y quedan registrados en el sistema.</p>
  </>
}
