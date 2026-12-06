import { useCallback, useState } from 'react'
import { Dialog } from '../../components/Dialog'
import { Icon } from '../../components/Icon'
import { EmptyState, LoadingBlock } from '../../components/ui'
import { useResource, useSettled } from '../../hooks/useResource'
import { financeApi } from '../../services/finance'
import { transportApi } from '../../services/transport'
import { statusLabels } from '../transport/model'
import { FinancePagination, ReadError } from './FinanceUi'

interface Choice { id: string; label: string; description: string; disabled: boolean }
export function ReferencePicker({ type, id, value, label, onChange, disabled = false, error, activeOnly = true, allowCancelled = false, required = false }: {
  type: 'category' | 'service'; id: string; value: string; label: string; onChange: (id: string, label: string) => void; disabled?: boolean; error?: string; activeOnly?: boolean; allowCancelled?: boolean; required?: boolean
}) {
  const [open, setOpen] = useState(false), title = type === 'category' ? 'Categoría' : 'Servicio asociado'
  return <div className="field"><label htmlFor={id}>{title}{required && ' *'}</label><div className="customer-picker-control"><button id={id} className="customer-picker-button" type="button" aria-haspopup="dialog" aria-invalid={!!error} aria-describedby={error ? id + '-error' : undefined} disabled={disabled} onClick={() => setOpen(true)}><span>{value ? label || (type === 'category' ? 'Categoría seleccionada' : 'Servicio seleccionado') : type === 'category' ? 'Buscar categoría' : 'Sin servicio · independiente'}</span><Icon name="search" /></button>{value && <button className="icon-button" type="button" disabled={disabled} aria-label={'Quitar ' + title.toLowerCase()} onClick={() => onChange('', '')}><Icon name="close" /></button>}</div>{error && <p className="field-error" id={id + '-error'}>{error}</p>}{open && <ChoiceDialog type={type} activeOnly={activeOnly} allowCancelled={allowCancelled} onClose={() => setOpen(false)} onSelect={(item) => { onChange(item.id, item.label); setOpen(false) }} />}</div>
}
function ChoiceDialog({ type, activeOnly, allowCancelled, onClose, onSelect }: { type: 'category' | 'service'; activeOnly: boolean; allowCancelled: boolean; onClose: () => void; onSelect: (item: Choice) => void }) {
  const [search, setSearch] = useState(''), [page, setPage] = useState(1), [revision, setRevision] = useState(0), settled = useSettled(search)
  const load = useCallback(async (signal: AbortSignal) => {
    if (type === 'category') {
      const result = await financeApi.categories({ page, pageSize: 10, search, ...(activeOnly ? { isActive: true } : {}) }, signal)
      return { total: result.totalCount, items: result.items.map((x): Choice => ({ id: x.id, label: x.name, description: x.isActive ? 'Activa' : 'Inactiva · historial', disabled: false })) }
    }
    const result = await transportApi.list({ page, pageSize: 10, search }, signal)
    return { total: result.totalCount, items: result.items.map((x): Choice => ({ id: x.id, label: x.code, description: x.customerName + ' · ' + statusLabels[x.status], disabled: !allowCancelled && x.status === 5 })) }
  }, [type, page, search, activeOnly, allowCancelled])
  const result = useResource(JSON.stringify([type, page, search, activeOnly, allowCancelled, revision]), load, settled)
  return <Dialog title={type === 'category' ? 'Seleccionar categoría' : 'Seleccionar servicio'} description={type === 'category' ? activeOnly ? 'Solo categorías activas, consultadas por páginas.' : 'Incluye categorías históricas inactivas.' : allowCancelled ? 'Busca por código, cliente, origen o destino.' : 'Los servicios cancelados se muestran para consulta y no se pueden seleccionar.'} busy={false} onClose={onClose}><label className="sr-only" htmlFor="finance-reference-search">Buscar referencia</label><input id="finance-reference-search" className="customer-search-input" type="search" maxLength={254} data-initial-focus value={search} onChange={(e) => { setSearch(e.target.value); setPage(1) }} placeholder={type === 'category' ? 'Buscar categoría…' : 'Buscar servicio…'} />{result.loading ? <LoadingBlock /> : result.error ? <ReadError message={result.error} retry={() => setRevision((n) => n + 1)} /> : !result.data?.items.length ? <EmptyState title="Sin coincidencias" description="Ajusta la búsqueda." /> : <ul className="customer-results">{result.data.items.map((item) => <li key={item.id}><button type="button" disabled={item.disabled} onClick={() => onSelect(item)}><span><strong>{item.label}</strong><small>{item.description}</small></span><span>{item.disabled ? 'No disponible' : 'Seleccionar'}</span></button></li>)}</ul>}<FinancePagination page={page} max={Math.max(1, Math.ceil((result.data?.total ?? 0) / 10))} total={result.data?.total} count={result.data?.items.length ?? 0} busy={result.loading || !!result.error} onPage={setPage} /></Dialog>
}
