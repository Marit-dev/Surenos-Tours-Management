import { useCallback, useState } from 'react'
import { Dialog } from '../../components/Dialog'
import { Icon } from '../../components/Icon'
import { EmptyState, LoadingBlock, Notice } from '../../components/ui'
import { useResource, useSettled } from '../../hooks/useResource'
import { catalogsApi } from '../../services/catalogs'

export function CustomerPicker({ value, label, onChange, disabled = false, error, activeOnly = true, id = 'service-customer' }: { value: string; label: string; onChange: (id: string, label: string) => void; disabled?: boolean; error?: string; activeOnly?: boolean; id?: string }) {
  const [open, setOpen] = useState(false)
  return <div className="field"><label htmlFor={id}>{activeOnly ? 'Cliente *' : 'Cliente'}</label><div className="customer-picker-control"><button id={id} className="customer-picker-button" type="button" disabled={disabled} aria-haspopup="dialog" aria-invalid={!!error} aria-describedby={error ? id + '-error' : undefined} onClick={() => setOpen(true)}><span>{value ? label || 'Cliente seleccionado' : activeOnly ? 'Buscar y seleccionar cliente activo' : 'Todos los clientes'}</span><Icon name="search" /></button>{value && <button type="button" className="icon-button" disabled={disabled} aria-label="Quitar selección de cliente" onClick={() => onChange('', '')}><Icon name="close" /></button>}</div>{error && <p className="field-error" id={id + '-error'}>{error}</p>}{open && <CustomerSearch activeOnly={activeOnly} onClose={() => setOpen(false)} onSelect={(selectedId, name) => { onChange(selectedId, name); setOpen(false) }} />}</div>
}
function CustomerSearch({ activeOnly, onClose, onSelect }: { activeOnly: boolean; onClose: () => void; onSelect: (id: string, label: string) => void }) {
  const [search, setSearch] = useState(''), [page, setPage] = useState(1), [revision, setRevision] = useState(0)
  const settled = useSettled(search)
  const load = useCallback((signal: AbortSignal) => catalogsApi.list('customers', { page, pageSize: 10, search, status: activeOnly ? 'active' : 'all' }, signal), [activeOnly, page, search])
  const result = useResource(JSON.stringify([search, page, revision, activeOnly]), load, settled)
  return <Dialog title={activeOnly ? 'Seleccionar cliente activo' : 'Filtrar por cliente'} description="Busca por nombre, apellido, teléfono o correo. Los resultados se consultan por páginas." busy={false} onClose={onClose}><label className="sr-only" htmlFor="customer-search">Buscar cliente</label><input className="customer-search-input" type="search" id="customer-search" maxLength={254} data-initial-focus value={search} onChange={(event) => { setSearch(event.target.value); setPage(1) }} placeholder="Buscar cliente…" />
    {result.loading ? <LoadingBlock label="Buscando clientes…" /> : result.error ? <><Notice>{result.error}</Notice><button className="text-button" type="button" onClick={() => setRevision((value) => value + 1)}>Volver a consultar clientes</button></> : !result.data?.items.length ? <EmptyState title="Sin coincidencias" description="Prueba con otra búsqueda." /> : <ul className="customer-results">{result.data.items.map((item) => 'firstName' in item && <li key={item.id}><button type="button" onClick={() => onSelect(item.id, item.firstName + ' ' + item.lastName)}><span><strong>{item.firstName} {item.lastName}</strong><small>{item.phone}{!item.isActive && ' · Inactivo'}</small></span><span>Seleccionar</span></button></li>)}</ul>}
    <div className="customer-pagination"><button type="button" className="button button-secondary button-small" disabled={result.loading || page <= 1} onClick={() => setPage((value) => value - 1)}>Clientes anteriores</button><span aria-live="polite">Página {page} · {result.data?.totalCount ?? '…'} clientes</span><button type="button" className="button button-secondary button-small" disabled={result.loading || !result.data || page * 10 >= result.data.totalCount} onClick={() => setPage((value) => value + 1)}>Más clientes</button></div>
  </Dialog>
}
