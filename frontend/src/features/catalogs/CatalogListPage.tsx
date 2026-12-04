import { useEffect, useState } from 'react'
import { Link, useLocation, useSearchParams } from 'react-router'
import { Icon } from '../../components/Icon'
import { EmptyState, LoadingBlock, Notice, PageHeading, StatusBadge } from '../../components/ui'
import type { CatalogKind } from '../../types/catalogs'
import { catalogDefinitions, entryName, entryValue, lastAvailablePage, queryFrom, withFilter, withPage } from './model'
import { useCatalogList } from './useCatalogs'

export default function CatalogListPage({ kind }: { kind: CatalogKind }) {
  const definition = catalogDefinitions[kind]
  const location = useLocation()
  const [parameters, setParameters] = useSearchParams()
  const query = queryFrom(parameters)
  const [revision, setRevision] = useState(0)
  const { data, loading, error } = useCatalogList(kind, query, revision)
  const maxPage = lastAvailablePage(data?.totalCount ?? 0, query.pageSize)
  useEffect(() => {
    if (data && !loading && query.page > maxPage) setParameters((current) => withPage(current, maxPage), { replace: true })
  }, [data, loading, query.page, maxPage, setParameters])
  const returnTo = location.pathname + location.search
  const nameColumns = kind === 'vehicles' ? ['Placa', 'Descripción', 'Capacidad'] : ['Nombre completo', 'Teléfono', kind === 'customers' ? 'Correo electrónico' : 'Número de licencia']
  const filtered = !!query.search || query.status !== 'all'
  return <>
    <PageHeading eyebrow="Operaciones" title={definition.title} description={`Consulta y gestiona el catálogo de ${definition.title.toLocaleLowerCase('es-DO')}.`}
      actions={<Link className="button button-primary" to={definition.base + '/nuevo'} state={{ returnTo }}><Icon name="plus" />{definition.create}</Link>} />
    <section className="card users-card" aria-labelledby="catalog-heading">
      <div className="card-heading"><div><h2 id="catalog-heading">{definition.title} registrados</h2><p>Información actualizada directamente desde el sistema.</p></div><span className="count-badge">{data ? `${data.totalCount} ${data.totalCount === 1 ? 'registro' : 'registros'}` : 'Consultando…'}</span></div>
      <div className="table-toolbar"><div className="search-control"><Icon name="search" /><label className="sr-only" htmlFor="catalog-search">Buscar {definition.title.toLocaleLowerCase('es-DO')}</label>
        <input id="catalog-search" type="search" maxLength={254} value={query.search} onChange={(event) => setParameters((current) => withFilter(current, 'buscar', event.target.value), { replace: true })} placeholder={definition.search} /></div>
        <div className="select-control filter-control"><label className="sr-only" htmlFor="catalog-status">Filtrar por estado</label><select id="catalog-status" value={query.status} onChange={(event) => setParameters((current) => withFilter(current, 'estado', event.target.value), { replace: true })}><option value="all">Todos los estados</option><option value="active">Activos</option><option value="inactive">Inactivos</option></select><Icon name="down" /></div>
      </div>
      {loading ? <LoadingBlock label={`Consultando ${definition.title.toLocaleLowerCase('es-DO')}…`} /> : error ? <div className="card-error"><Notice>{error}</Notice><button type="button" className="button button-secondary" onClick={() => setRevision((value) => value + 1)}>Volver a consultar</button></div> : !data?.items.length ?
        <EmptyState title={filtered ? 'No encontramos coincidencias' : 'Aún no hay registros'} description={filtered ? 'Prueba con otra búsqueda o cambia el estado seleccionado.' : `Los ${definition.title.toLocaleLowerCase('es-DO')} que registres aparecerán aquí.`}>
          {filtered && <button type="button" className="button button-secondary" onClick={() => setParameters({})}>Limpiar filtros</button>}
        </EmptyState> : <div className="table-scroll" role="region" aria-label={`Listado de ${definition.title.toLocaleLowerCase('es-DO')}`} tabIndex={0}>
          <table><caption className="sr-only">{definition.title}: datos, estado y acciones</caption><thead><tr>{nameColumns.map((name) => <th scope="col" key={name}>{name}</th>)}<th scope="col">Estado</th><th scope="col"><span className="sr-only">Acciones</span></th></tr></thead>
            <tbody>{data.items.map((entry) => <tr key={entry.id}>
              <td><strong>{entryName(entry)}</strong></td>
              <td>{entryValue(entry, kind === 'vehicles' ? 'description' : 'phone')}</td>
              <td>{entryValue(entry, kind === 'vehicles' ? 'capacity' : kind === 'customers' ? 'email' : 'licenseNumber') || '—'}{kind === 'vehicles' && ' pasajeros'}</td>
              <td><StatusBadge active={entry.isActive} /></td>
              <td><div className="row-actions"><Link className="row-action" to={`${definition.base}/${entry.id}`} state={{ returnTo }} aria-label={`Ver ${entryName(entry)}`}><Icon name="eye" />Ver</Link><Link className="icon-button" to={`${definition.base}/${entry.id}/editar`} state={{ returnTo }} aria-label={`Editar ${entryName(entry)}`} title="Editar registro"><Icon name="edit" /></Link></div></td>
            </tr>)}</tbody>
          </table>
        </div>}
      <div className="table-footer"><p aria-live="polite">{data ? `${data.items.length} en esta página · ${data.totalCount} ${data.totalCount === 1 ? 'coincidencia' : 'coincidencias'}` : 'La búsqueda y los filtros se aplican a todo el catálogo.'}</p><nav className="pagination" aria-label={`Páginas de ${definition.title.toLocaleLowerCase('es-DO')}`}>
        <button type="button" className="button button-secondary button-small" disabled={loading || !!error || query.page <= 1} onClick={() => setParameters((current) => withPage(current, query.page - 1))}>Anterior</button><span>Página {query.page} de {maxPage}</span><button type="button" className="button button-secondary button-small" disabled={loading || !!error || query.page >= maxPage} onClick={() => setParameters((current) => withPage(current, query.page + 1))}>Siguiente</button>
      </nav></div>
    </section><p className="page-footnote"><Icon name="shield" />La desactivación conserva los registros históricos y requiere que no existan operaciones abiertas.</p>
  </>
}
