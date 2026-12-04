import { useRef, useState } from 'react'
import type { FormEvent } from 'react'
import { Link, useLocation, useNavigate, useParams } from 'react-router'
import { TextField } from '../../components/Fields'
import { Icon } from '../../components/Icon'
import { LoadingBlock, Notice, PageHeading, Spinner } from '../../components/ui'
import { ApiError, messageOf } from '../../services/api'
import { catalogsApi } from '../../services/catalogs'
import type { CatalogEntry, CatalogKind } from '../../types/catalogs'
import { catalogDefinitions, catalogPayload, formValues, returnToList, validateCatalog } from './model'
import type { FieldName } from './model'
import { useCatalogEntry } from './useCatalogs'

export function CatalogForm({ kind, existing }: { kind: CatalogKind; existing?: CatalogEntry }) {
  const definition = catalogDefinitions[kind]
  const location = useLocation()
  const navigate = useNavigate()
  const returnTo = returnToList((location.state as { returnTo?: unknown } | null)?.returnTo, definition.base)
  const [values, setValues] = useState(() => formValues(existing))
  const [errors, setErrors] = useState<Partial<Record<FieldName, string>>>({})
  const [error, setError] = useState('')
  const [busy, setBusy] = useState(false)
  const pending = useRef(false)
  const form = useRef<HTMLFormElement>(null)
  const cancelTo = existing ? `${definition.base}/${existing.id}` : returnTo
  async function submit(event: FormEvent) {
    event.preventDefault()
    if (pending.current) return
    const invalid = validateCatalog(kind, values)
    setErrors(invalid); setError('')
    if (Object.keys(invalid).length) { queueMicrotask(() => form.current?.querySelector<HTMLElement>('[aria-invalid="true"]')?.focus()); return }
    pending.current = true; setBusy(true)
    try {
      const body = catalogPayload(kind, values)
      const entry = existing ? await catalogsApi.update(kind, existing.id, body) : await catalogsApi.create(kind, body)
      navigate(`${definition.base}/${entry.id}`, { replace: true, state: { returnTo, notice: existing ? 'Los cambios se guardaron correctamente.' : definition.created } })
    } catch (failure) {
      setError(messageOf(failure))
      if (failure instanceof ApiError) {
        if (failure.code === 'duplicate_license_plate') setErrors({ licensePlate: failure.message })
        else if (failure.status === 400) for (const field of definition.fields) {
          if (failure.fields.some((name) => name.toLowerCase() === field.name.toLowerCase())) setErrors((current) => ({ ...current, [field.name]: 'Revisa el valor de este campo.' }))
        }
      }
    } finally { pending.current = false; setBusy(false) }
  }
  return <>
    <Link className="back-link" to={cancelTo} state={{ returnTo }}>Volver a {existing ? 'la ficha' : definition.title.toLocaleLowerCase('es-DO')}</Link>
    <PageHeading eyebrow={`Operaciones · ${definition.title}`} title={existing ? `Editar ${definition.singular}` : definition.create} description={existing ? 'Actualiza los datos de este registro.' : `Completa los datos para registrar un ${definition.singular}.`} />
    <div className="form-layout"><form ref={form} className="card profile-form" noValidate onSubmit={(event) => { void submit(event) }}>
      <div className="form-section"><div className="form-section-title"><span className="section-icon"><Icon name={definition.icon} /></span><div><h2>Datos del {definition.singular}</h2><p>Los campos con asterisco (*) son obligatorios.</p></div></div>
        <div className="field-grid">{definition.fields.map((field) => <TextField key={field.name} id={'catalog-' + field.name} name={field.name} label={field.label + (field.optional ? ' (opcional)' : ' *')} type={field.type ?? 'text'}
          maxLength={field.max} {...(field.type === 'number' ? { min: 1, max: 2147483647, step: 1, inputMode: 'numeric' as const } : {})} autoComplete="off" required={!field.optional} hint={field.hint} value={values[field.name]} onValue={(value) => setValues((current) => ({ ...current, [field.name]: value }))} error={errors[field.name]} disabled={busy} />)}</div>
      </div>
      {error && <div className="form-error"><Notice>{error}</Notice></div>}
      <div className="form-actions"><Link className={'button button-secondary ' + (busy ? 'is-disabled' : '')} to={cancelTo} state={{ returnTo }} aria-disabled={busy} onClick={(event) => { if (pending.current) event.preventDefault() }}>Cancelar</Link><button type="submit" className="button button-primary" disabled={busy}>{busy ? <><Spinner />Guardando…</> : 'Guardar'}</button></div>
    </form><aside className="form-guidance"><div className="guidance-icon"><Icon name="shield" /></div><h2>Información organizada</h2><p>Revisa los datos antes de guardarlos. Podrás actualizarlos desde la ficha del registro.</p><div className="guidance-divider" /><h3>Historial protegido</h3><p>Los registros se desactivan sin eliminar su información histórica.</p><h3>Datos necesarios</h3><p>Utiliza únicamente los campos disponibles para este catálogo.</p></aside></div>
  </>
}

function EditCatalog({ kind, id }: { kind: CatalogKind; id: string }) {
  const [revision, setRevision] = useState(0)
  const result = useCatalogEntry(kind, id, revision)
  if (result.loading) return <LoadingBlock label="Consultando los datos del registro…" />
  if (result.error || !result.data) return <><Link className="back-link" to={catalogDefinitions[kind].base}>Volver al listado</Link><Notice>{result.error || 'No se encontró el registro.'}</Notice><button className="button button-secondary" type="button" onClick={() => setRevision((value) => value + 1)}>Volver a consultar</button></>
  return <CatalogForm kind={kind} existing={result.data} />
}
export default function CatalogFormPage({ kind }: { kind: CatalogKind }) {
  const { id } = useParams()
  return id ? <EditCatalog key={kind + id} kind={kind} id={id} /> : <CatalogForm key={kind} kind={kind} />
}
