import { useRef, useState } from 'react'
import type { FormEvent } from 'react'
import { Link, useLocation, useParams } from 'react-router'
import { Dialog } from '../../components/Dialog'
import { Icon } from '../../components/Icon'
import { LoadingBlock, Notice, PageHeading, Spinner, StatusBadge } from '../../components/ui'
import { messageOf } from '../../services/api'
import { catalogsApi } from '../../services/catalogs'
import type { CatalogEntry, CatalogKind } from '../../types/catalogs'
import { catalogDefinitions, entryName, entryValue, returnToList } from './model'
import { useCatalogEntry } from './useCatalogs'

export function CatalogStatusDialog({ kind, entry, onClose, onSaved }: { kind: CatalogKind; entry: CatalogEntry; onClose: () => void; onSaved: () => void }) {
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState('')
  const pending = useRef(false)
  const verb = entry.isActive ? 'Desactivar' : 'Activar'
  async function submit(event: FormEvent) {
    event.preventDefault()
    if (pending.current) return
    pending.current = true; setBusy(true); setError('')
    try { await catalogsApi.status(kind, entry.id, !entry.isActive); onSaved() }
    catch (failure) { setError(messageOf(failure)) }
    finally { pending.current = false; setBusy(false) }
  }
  return <Dialog title={`${verb} ${catalogDefinitions[kind].singular}`} description={entry.isActive ? 'Desactívalo para dejar de utilizarlo en nuevas operaciones. Su información histórica se conserva. El sistema verificará si tiene operaciones abiertas.' : 'El registro volverá a estar activo, conservando su información.'} busy={busy} onClose={onClose}>
    <div className="dialog-person"><Icon name={catalogDefinitions[kind].icon} /><strong>{entryName(entry)}</strong></div>
    <form onSubmit={(event) => { void submit(event) }}>{error && <Notice>{error}</Notice>}<div className="dialog-actions"><button className="button button-secondary" type="button" disabled={busy} onClick={onClose} data-initial-focus>Cancelar</button><button className={'button ' + (entry.isActive ? 'button-danger' : 'button-primary')} type="submit" disabled={busy}>{busy ? <><Spinner />Guardando…</> : `${verb} registro`}</button></div></form>
  </Dialog>
}

export default function CatalogDetailPage({ kind }: { kind: CatalogKind }) {
  const { id = '' } = useParams()
  const location = useLocation()
  const definition = catalogDefinitions[kind]
  const state = location.state as { returnTo?: unknown; notice?: unknown } | null
  const returnTo = returnToList(state?.returnTo, definition.base)
  const [revision, setRevision] = useState(0)
  const [dialog, setDialog] = useState(false)
  const [success, setSuccess] = useState<{ id: string; message: string } | null>(null)
  const notice = success?.id === id ? success.message : typeof state?.notice === 'string' ? state.notice : ''
  const result = useCatalogEntry(kind, id, revision)
  if (result.loading) return <LoadingBlock label="Consultando la ficha…" />
  if (result.error || !result.data) return <><Link className="back-link" to={returnTo}>Volver al listado</Link><Notice>{result.error || 'No se encontró el registro.'}</Notice><button className="button button-secondary" type="button" onClick={() => setRevision((value) => value + 1)}>Volver a consultar</button></>
  const entry = result.data
  return <>
    <Link className="back-link" to={returnTo}>Volver a {definition.title.toLocaleLowerCase('es-DO')}</Link>
    <PageHeading eyebrow={`Operaciones · Ficha de ${definition.singular}`} title={entryName(entry)} description={`Información y estado del ${definition.singular}.`} actions={<Link className="button button-secondary" to={`${definition.base}/${id}/editar`} state={{ returnTo }}><Icon name="edit" />Editar datos</Link>} />
    {notice && <Notice kind="success">{notice}</Notice>}
    <div className="detail-layout"><section className="card identity-card"><div className="identity-header"><span className="catalog-identity-icon"><Icon name={definition.icon} /></span><h2>{entryName(entry)}</h2><StatusBadge active={entry.isActive} /></div>
      <dl className="profile-data">{definition.fields.map((field) => <div key={field.name}><dt>{field.label}</dt><dd>{entryValue(entry, field.name) || 'No registrado'}{field.name === 'capacity' && ' pasajeros'}</dd></div>)}</dl>
    </section><section className="card access-card"><div className="card-heading"><div><h2>Estado del registro</h2><p>Conserva su información y su historial.</p></div><Icon name="shield" /></div><div className="access-row"><div><h3>{entry.isActive ? 'Desactivar registro' : 'Reactivar registro'}</h3><p>{entry.isActive ? 'La desactivación está sujeta a las operaciones abiertas asociadas.' : 'Permite volver a utilizar este registro activo.'}</p></div><button type="button" className={'button button-small ' + (entry.isActive ? 'button-danger-outline' : 'button-primary')} onClick={() => setDialog(true)}>{entry.isActive ? 'Desactivar' : 'Activar'}</button></div></section></div>
    {dialog && <CatalogStatusDialog kind={kind} entry={entry} onClose={() => setDialog(false)} onSaved={() => { setDialog(false); setSuccess({ id, message: entry.isActive ? 'El registro se desactivó correctamente.' : 'El registro se activó correctamente.' }); setRevision((value) => value + 1) }} />}
  </>
}
