import { useRef, useState } from 'react'
import type { FormEvent } from 'react'
import { Link, useLocation, useNavigate, useParams } from 'react-router'
import { Dialog } from '../../components/Dialog'
import { TextField } from '../../components/Fields'
import { Icon } from '../../components/Icon'
import { LoadingBlock, Notice, PageHeading, Spinner } from '../../components/ui'
import { ApiError, messageOf } from '../../services/api'
import { transportApi } from '../../services/transport'
import type { TransportService } from '../../types/transport'
import { CustomerPicker } from './CustomerPicker'
import type { FormErrors, LegValues } from './model'
import { currencyLabels, moneyNumber, resourceIssues, serviceMoney, servicePayload, servicesReturn, serviceValues, validateService } from './model'
import { SelectField } from './TransportUi'
import { useAvailability, useService } from './useTransport'

type ResourceResult = ReturnType<typeof useAvailability>
function LegFields({ name, value, onChange, availability, disabled, errors, retry }: { name: 'outbound' | 'return'; value: LegValues; onChange: (value: LegValues) => void; availability: ResourceResult; disabled: boolean; errors: FormErrors; retry: () => void }) {
  const title = name === 'outbound' ? 'Trayecto de ida' : 'Trayecto de regreso'
  const issues = resourceIssues(value, availability.data)
  const field = (key: 'origin' | 'destination' | 'departure' | 'arrival', label: string, temporal = false) => <TextField id={name + '-' + key} label={label + ' *'} value={value[key]} onValue={(text) => onChange({ ...value, [key]: text })} disabled={disabled} required type={temporal ? 'datetime-local' : 'text'} {...(temporal ? { step: 1 } : { maxLength: 200 })} error={errors[name + '.' + key]} />
  return <section className="card service-form-section" aria-labelledby={name + '-heading'}><div className="service-section-heading"><span className="section-icon"><Icon name="calendar" /></span><div><h2 id={name + '-heading'}>{title}</h2><p>Horarios en República Dominicana.</p></div></div><div className="field-grid">{field('origin', 'Origen')}{field('destination', 'Destino')}{field('departure', 'Fecha y hora de salida', true)}{field('arrival', 'Fecha y hora de llegada', true)}</div>
    <div className="service-resource-heading"><h3>Asignación de recursos</h3><span className="field-hint">Opcional mientras esté pendiente</span></div>
    {availability.valid && !availability.error && <button type="button" className="text-button" disabled={disabled || availability.loading} onClick={retry}>Actualizar disponibilidad del {name === 'outbound' ? 'trayecto de ida' : 'trayecto de regreso'}</button>}
    {!availability.valid ? <p className="field-hint">Indica horarios válidos y pasajeros para consultar disponibilidad.</p> : availability.loading ? <p role="status" className="field-hint">Comprobando disponibilidad… Las selecciones anteriores están por verificar.</p> : availability.error ? <><Notice>{availability.error}</Notice><button type="button" className="text-button" disabled={disabled} onClick={retry}>Volver a consultar disponibilidad</button></> : <p className="field-hint">Disponibilidad orientativa; se validará de nuevo al guardar.</p>}
    <div className="field-grid"><SelectField id={name + '-driver'} label="Conductor" value={value.driverId} disabled={disabled || availability.loading || !availability.valid || !!availability.error} error={issues.driver ? 'Este conductor ya no está disponible. Selecciona otro o déjalo sin asignar.' : errors[name + '.driverId']} onValue={(id) => onChange({ ...value, driverId: id, driverLabel: availability.data?.drivers.find((item) => item.id === id)?.label ?? '' })}><option value="">Sin asignar</option>{value.driverId && !availability.data?.drivers.some((item) => item.id === value.driverId) && <option value={value.driverId}>{value.driverLabel || 'Conductor seleccionado'} · Por verificar / no disponible</option>}{availability.data?.drivers.map((item) => <option key={item.id} value={item.id}>{item.label}</option>)}</SelectField>
      <SelectField id={name + '-vehicle'} label="Vehículo" value={value.vehicleId} disabled={disabled || availability.loading || !availability.valid || !!availability.error} error={issues.vehicle ? 'Este vehículo no está disponible para estos horarios o pasajeros. Selecciona otro o déjalo sin asignar.' : errors[name + '.vehicleId']} onValue={(id) => onChange({ ...value, vehicleId: id, vehicleLabel: availability.data?.vehicles.find((item) => item.id === id)?.licensePlate ?? '' })}><option value="">Sin asignar</option>{value.vehicleId && !availability.data?.vehicles.some((item) => item.id === value.vehicleId) && <option value={value.vehicleId}>{value.vehicleLabel || 'Vehículo seleccionado'} · Por verificar / no disponible</option>}{availability.data?.vehicles.map((item) => <option key={item.id} value={item.id}>{item.licensePlate} · {item.description} · {item.capacity} pasajeros</option>)}</SelectField></div>
    {(value.driverId || value.vehicleId) && <button type="button" className="text-button" disabled={disabled} onClick={() => onChange({ ...value, driverId: '', vehicleId: '', driverLabel: '', vehicleLabel: '' })}>Dejar recursos sin asignar</button>}
  </section>
}

export function ServiceForm({ existing, onReload }: { existing?: TransportService; onReload?: () => void }) {
  const [values, setValues] = useState(() => serviceValues(existing)), [errors, setErrors] = useState<FormErrors>({})
  const [busy, setBusy] = useState(false), [error, setError] = useState(''), [conflict, setConflict] = useState(false), [uncertain, setUncertain] = useState(false), [reload, setReload] = useState(false), [revision, setRevision] = useState(0)
  const pending = useRef(false), form = useRef<HTMLFormElement>(null)
  const location = useLocation(), navigate = useNavigate()
  const returnTo = servicesReturn((location.state as { returnTo?: unknown } | null)?.returnTo)
  const cancelTo = existing ? '/servicios/' + existing.id : returnTo
  const outbound = useAvailability(values.outbound, values.passengers, true, revision), back = useAvailability(values.return, values.passengers, values.tripType === 2, revision)
  async function submit(event: FormEvent) {
    event.preventDefault()
    if (pending.current || uncertain) return
    const invalid = validateService(values)
    for (const name of values.tripType === 2 ? ['outbound', 'return'] as const : ['outbound'] as const) {
      const availability = name === 'outbound' ? outbound : back, leg = values[name], issues = resourceIssues(leg, availability.data)
      if (leg.driverId && (!availability.data || issues.driver)) invalid[name + '.driverId'] = 'Verifica la disponibilidad y selecciona un conductor compatible.'
      if (leg.vehicleId && (!availability.data || issues.vehicle)) invalid[name + '.vehicleId'] = 'Verifica la disponibilidad y selecciona un vehículo compatible.'
    }
    setErrors(invalid); setError('')
    if (Object.keys(invalid).length) { queueMicrotask(() => form.current?.querySelector<HTMLElement>('[aria-invalid="true"]')?.focus()); return }
    pending.current = true; setBusy(true)
    try {
      const body = servicePayload(values, existing?.rowVersion)
      const response = existing ? await transportApi.update(existing.id, body) : await transportApi.create(body)
      navigate('/servicios/' + response.id, { replace: true, state: { returnTo, notice: existing ? 'Los cambios del servicio se guardaron correctamente.' : 'El servicio se registró correctamente.' } })
    } catch (failure) {
      setError(messageOf(failure))
      if (failure instanceof ApiError) {
        setConflict(failure.code === 'service_concurrency_conflict')
        if (!existing && (failure.status === 0 || failure.status >= 500)) setUncertain(true)
      }
    } finally { pending.current = false; setBusy(false) }
  }
  const selectedUnverified = (values.outbound.driverId || values.outbound.vehicleId) && !outbound.data || values.tripType === 2 && (values.return.driverId || values.return.vehicleId) && !back.data
  const amount = moneyNumber(values.amount)
  return <><Link className="back-link" to={cancelTo} state={{ returnTo }}>Volver a {existing ? 'la ficha' : 'servicios'}</Link><PageHeading eyebrow="Operaciones · Servicios" title={existing ? 'Editar servicio' : 'Nuevo servicio'} description="Registra la información del viaje y sus trayectos en un solo lugar." />
    <form className="service-form" ref={form} noValidate onChangeCapture={() => setErrors({})} onSubmit={(event) => { void submit(event) }}>
      <section className="card service-form-section"><div className="service-section-heading"><span className="section-icon"><Icon name="users" /></span><div><h2>Información general</h2><p>Los campos con asterisco (*) son obligatorios.</p></div></div><CustomerPicker value={values.customerId} label={values.customerName} disabled={busy} error={errors.customerId} onChange={(id, label) => setValues((current) => ({ ...current, customerId: id, customerName: label }))} />
        <div className="service-general-grid"><fieldset className="service-trip-options" disabled={busy}><legend>Tipo de viaje *</legend><label><input type="radio" name="tripType" checked={values.tripType === 1} onChange={() => setValues((current) => ({ ...current, tripType: 1 }))} />Solo ida</label><label><input type="radio" name="tripType" checked={values.tripType === 2} onChange={() => setValues((current) => ({ ...current, tripType: 2 }))} />Ida y vuelta</label></fieldset><TextField id="service-passengers" label="Cantidad de pasajeros *" value={values.passengers} type="number" min={1} max={2147483647} step={1} required inputMode="numeric" disabled={busy} error={errors.passengers} onValue={(value) => setValues((current) => ({ ...current, passengers: value }))} /></div>
        {existing?.tripType === 2 && values.tripType === 1 && <Notice kind="info">Al guardar, el regreso se retirará del itinerario actual y se conservará en el historial.</Notice>}
      </section>
      <LegFields name="outbound" value={values.outbound} availability={outbound} errors={errors} disabled={busy} retry={() => setRevision((value) => value + 1)} onChange={(value) => setValues((current) => ({ ...current, outbound: value }))} />
      {values.tripType === 2 && <LegFields name="return" value={values.return} availability={back} errors={errors} disabled={busy} retry={() => setRevision((value) => value + 1)} onChange={(value) => setValues((current) => ({ ...current, return: value }))} />}
      <section className="card service-form-section"><div className="service-section-heading"><span className="section-icon"><Icon name="calendar" /></span><div><h2>Información económica</h2><p>Un precio acordado para el servicio completo.</p></div></div><div className="field-grid"><TextField id="service-amount" label="Precio total acordado *" inputMode="decimal" required value={values.amount} disabled={busy} maxLength={20} hint="Usa punto decimal y hasta dos decimales." error={errors.amount} onValue={(value) => setValues((current) => ({ ...current, amount: value }))} /><SelectField id="service-currency" label="Moneda *" value={String(values.currency)} disabled={busy} error={errors.currency} onValue={(value) => setValues((current) => ({ ...current, currency: value === '2' ? 2 : 1 }))}>{Object.entries(currencyLabels).map(([key, label]) => <option key={key} value={key}>{label}</option>)}</SelectField></div><div className="service-total"><span>Total del servicio</span><strong>{amount !== null ? serviceMoney(amount, values.currency) : '—'}</strong></div><p className="field-hint">La cuenta por cobrar se generará al confirmar. No se registrará un ingreso automáticamente.</p></section>
      {error && <Notice>{error}</Notice>}
      {conflict && <Notice kind="info">Otro usuario modificó el servicio. Tus cambios y la versión original se conservan. <Link className="text-button" to={'/servicios/' + existing?.id} target="_blank" rel="noreferrer">Consultar versión actual en otra pestaña</Link><button type="button" className="text-button" onClick={() => setReload(true)}>Recargar formulario y descartar cambios locales</button></Notice>}
      {uncertain && <Notice kind="info">No se pudo confirmar el resultado del registro. Consulta el listado antes de volver a enviar para evitar duplicados. <Link className="text-button" target="_blank" rel="noreferrer" to="/servicios">Consultar servicios</Link><button type="button" className="text-button" onClick={() => setUncertain(false)}>Ya consulté el listado; permitir otro intento</button></Notice>}
      <div className="service-form-actions"><Link className={'button button-secondary ' + (busy ? 'is-disabled' : '')} to={cancelTo} state={{ returnTo }} aria-disabled={busy} onClick={(event) => { if (pending.current) event.preventDefault() }}>Cancelar</Link><button type="submit" className="button button-primary" disabled={busy || uncertain || !!selectedUnverified}>{busy ? <><Spinner />Guardando…</> : 'Guardar servicio'}</button></div>
    </form>{reload && <Dialog title="Recargar el formulario" description="Se descartarán los cambios locales y se consultará la versión actual. No se volverá a enviar ninguna escritura automáticamente." busy={false} onClose={() => setReload(false)}><div className="dialog-actions"><button type="button" className="button button-secondary" data-initial-focus onClick={() => setReload(false)}>Conservar mis cambios</button><button type="button" className="button button-primary" onClick={onReload}>Descartar y recargar</button></div></Dialog>}
  </>
}
function EditService({ id }: { id: string }) {
  const [revision, setRevision] = useState(0), result = useService(id, revision)
  if (result.loading) return <LoadingBlock label="Consultando el servicio…" />
  if (result.error || !result.data) return <><Notice>{result.error || 'No se encontró el servicio.'}</Notice><button className="button button-secondary" type="button" onClick={() => setRevision((value) => value + 1)}>Volver a consultar</button></>
  if (result.data.status !== 1 || !result.data.availableActions.includes('edit')) return <Notice kind="info">Este servicio no admite edición ni reasignación. <Link className="text-button" to={'/servicios/' + id}>Consultar ficha</Link></Notice>
  return <ServiceForm key={id + ':' + revision} existing={result.data} onReload={() => setRevision((value) => value + 1)} />
}
export default function ServiceFormPage() { const { id } = useParams(); return id ? <EditService key={id} id={id} /> : <ServiceForm /> }
