import { useRef, useState } from 'react'
import type { FormEvent } from 'react'
import { Link, useLocation, useParams } from 'react-router'
import { Dialog } from '../../components/Dialog'
import { TextField } from '../../components/Fields'
import { Icon } from '../../components/Icon'
import { LoadingBlock, Notice, PageHeading, Spinner } from '../../components/ui'
import { useAuth } from '../../hooks/useAuth'
import { ApiError, messageOf } from '../../services/api'
import { transportApi } from '../../services/transport'
import type { Leg, TransportService } from '../../types/transport'
import { formatDate } from '../../utils/format'
import { canCancel, canComplete, canStart, serviceMoney, servicesReturn, tripLabels, validCalendarDate } from './model'
import { OperationalBadge } from './TransportUi'
import { useService } from './useTransport'

export type Operation = { kind: 'confirm' | 'cancel' | 'start' | 'complete'; leg?: Leg; service: TransportService }
const titles = { confirm: 'Confirmar servicio', cancel: 'Cancelar servicio', start: 'Iniciar trayecto', complete: 'Completar trayecto' }
const descriptions = {
  confirm: 'El servicio quedará confirmado y se generará una única cuenta por cobrar. No se registrará un ingreso. Cliente, precio, moneda, itinerario y asignaciones quedarán bloqueados.',
  cancel: 'Se conservará el historial. Una cuenta por cobrar sin actividad podrá anularse cuando corresponda. No se realizarán devoluciones ni se eliminarán movimientos financieros.',
  start: 'El trayecto pasará a estar en proceso. Revisa el servicio y el trayecto antes de continuar.',
  complete: 'Se marcará este trayecto como completado. El servicio finalizará cuando todos sus trayectos estén completos.',
}
export function ServiceOperationDialog({ operation, onClose, onSaved, onRefresh }: { operation: Operation; onClose: () => void; onSaved: (service: TransportService, message: string) => void; onRefresh: () => void }) {
  const [reason, setReason] = useState(''), [dueDate, setDueDate] = useState(''), [error, setError] = useState(''), [fieldError, setFieldError] = useState(''), [busy, setBusy] = useState(false), [conflict, setConflict] = useState(false)
  const pending = useRef(false)
  async function submit(event: FormEvent) {
    event.preventDefault()
    if (pending.current) return
    setFieldError(''); setError('')
    if (operation.kind === 'cancel' && (!reason.trim() || reason.trim().length > 500)) { setFieldError('Escribe un motivo de hasta 500 caracteres.'); return }
    if (operation.kind === 'confirm' && dueDate && !validCalendarDate(dueDate)) { setFieldError('Indica una fecha de vencimiento válida.'); return }
    pending.current = true; setBusy(true)
    const { service, kind, leg } = operation
    try {
      const version = { rowVersion: service.rowVersion }
      const result = kind === 'confirm' ? await transportApi.confirm(service.id, { ...version, dueDate: dueDate || null }) : kind === 'cancel' ? await transportApi.cancel(service.id, { ...version, reason: reason.trim() }) : kind === 'start' ? await transportApi.start(service.id, leg!.id, version) : await transportApi.complete(service.id, leg!.id, version)
      onSaved(result, { confirm: 'El servicio se confirmó correctamente. La cuenta por cobrar fue generada; no se registró un ingreso.', cancel: 'El servicio se canceló correctamente. Su historial se conserva.', start: 'El trayecto se inició correctamente.', complete: 'El trayecto se completó correctamente.' }[kind])
    } catch (failure) { setError(messageOf(failure)); setConflict(failure instanceof ApiError && failure.code === 'service_concurrency_conflict') }
    finally { pending.current = false; setBusy(false) }
  }
  return <Dialog title={titles[operation.kind]} description={descriptions[operation.kind]} busy={busy} onClose={onClose}><div className="service-dialog-summary"><strong>{operation.service.code}</strong><span>{operation.leg ? operation.leg.legType === 1 ? 'Trayecto de ida' : 'Trayecto de regreso' : operation.service.customerName}</span></div><form onSubmit={(event) => { void submit(event) }} noValidate>
    {operation.kind === 'confirm' && <TextField id="service-due-date" label="Fecha de vencimiento (opcional)" type="date" value={dueDate} onValue={setDueDate} disabled={busy} error={fieldError} hint="Fecha de calendario; no se convierte a UTC." />}
    {operation.kind === 'cancel' && <div className="field"><label htmlFor="service-cancel-reason">Motivo de cancelación *</label><textarea id="service-cancel-reason" required maxLength={500} value={reason} onChange={(event) => setReason(event.target.value)} disabled={busy} aria-invalid={!!fieldError} aria-describedby="service-cancel-reason-hint" /><p id="service-cancel-reason-hint" className={fieldError ? 'field-error' : 'field-hint'}>{fieldError || 'Hasta 500 caracteres. No incluyas información sensible innecesaria.'}</p></div>}
    {error && <Notice>{error}</Notice>}{conflict && <Notice kind="info">La versión original se conserva. Para ver los cambios, cierra este diálogo y consulta la ficha actual. Esto descarta el motivo o vencimiento que hayas escrito. <button type="button" className="text-button" onClick={onRefresh}>Cerrar y consultar versión actual</button></Notice>}
    <div className="dialog-actions"><button className="button button-secondary" type="button" disabled={busy} data-initial-focus onClick={onClose}>Volver</button><button className={'button ' + (operation.kind === 'cancel' ? 'button-danger' : 'button-primary')} type="submit" disabled={busy}>{busy ? <><Spinner />Procesando…</> : titles[operation.kind]}</button></div>
  </form></Dialog>
}
function LegCard({ leg, service, historical = false, onAction }: { leg: Leg; service: TransportService; historical?: boolean; onAction: (operation: Operation) => void }) {
  return <section className="card service-leg-card"><div className="service-leg-heading"><h2>{leg.legType === 1 ? 'Trayecto de ida' : 'Trayecto de regreso'}{historical && ' · Histórico'}</h2><OperationalBadge status={leg.status} /></div><div className="service-leg-route"><div><span>Origen</span><strong>{leg.origin}</strong></div><Icon name="vehicle" /><div><span>Destino</span><strong>{leg.destination}</strong></div></div><dl className="service-leg-data"><div><dt>Salida programada</dt><dd>{formatDate(leg.departureAt, true)}</dd></div><div><dt>Llegada programada</dt><dd>{formatDate(leg.arrivalAt, true)}</dd></div><div><dt>Conductor</dt><dd>{leg.driverName || 'Sin asignar'}</dd></div><div><dt>Vehículo</dt><dd>{leg.licensePlate || 'Sin asignar'}</dd></div></dl>
    {!historical && canStart(service, leg) && <button type="button" className="button button-primary service-leg-action" onClick={() => onAction({ kind: 'start', leg, service })}>Iniciar trayecto</button>}
    {!historical && canComplete(service, leg) && <button type="button" className="button button-primary service-leg-action" onClick={() => onAction({ kind: 'complete', leg, service })}>Completar trayecto</button>}
    {!historical && leg.legType === 2 && leg.status === 2 && service.legs.find((item) => item.legType === 1)?.status !== 4 && <p className="field-hint">El regreso podrá iniciarse después de completar la ida.</p>}
  </section>
}
function ServiceDetail({ id }: { id: string }) {
  const location = useLocation(), auth = useAuth()
  const [revision, setRevision] = useState(0), [saved, setSaved] = useState<TransportService | null>(null), [operation, setOperation] = useState<Operation | null>(null), [notice, setNotice] = useState(''), [copyError, setCopyError] = useState('')
  const result = useService(id, revision), service = saved?.id === id ? saved : result.data
  const state = location.state as { returnTo?: unknown; notice?: unknown } | null
  const returnTo = servicesReturn(state?.returnTo), administrator = auth.user?.roles.includes('Administrator') ?? false
  function refresh() { setOperation(null); setSaved(null); setNotice(''); setRevision((value) => value + 1) }
  if (result.loading && !saved) return <LoadingBlock label="Consultando el servicio…" />
  if (!service || result.error && !saved) return <><Link className="back-link" to={returnTo}>Volver a servicios</Link><Notice>{result.error || 'No se encontró el servicio.'}</Notice><button className="button button-secondary" type="button" onClick={refresh}>Volver a consultar</button></>
  const completeAssignments = service.legs.every((leg) => !!leg.driverId && !!leg.vehicleId)
  const message = notice || (typeof state?.notice === 'string' ? state.notice : '')
  async function copyCode() { try { await navigator.clipboard.writeText(service!.code); setNotice('El código se copió correctamente.'); setCopyError('') } catch { setCopyError('No fue posible copiar. Puedes seleccionar el código completo que aparece en la ficha.') } }
  return <><Link className="back-link" to={returnTo}>Volver a servicios</Link><PageHeading eyebrow="Operaciones · Ficha de servicio" title={'Servicio ' + service.code} description={tripLabels[service.tripType] + ' · ' + service.customerName} actions={<><OperationalBadge status={service.status} /><button type="button" className="button button-secondary" onClick={() => { void copyCode() }}>Copiar código</button>{service.status === 1 && service.availableActions.includes('edit') && <Link className="button button-secondary" to={'/servicios/' + id + '/editar'} state={{ returnTo }}><Icon name="edit" />Editar servicio</Link>}</>} />
    {message && <Notice kind="success">{message}</Notice>}{copyError && <Notice>{copyError}</Notice>}
    <div className="service-metrics"><div className="card"><span>Pasajeros</span><strong>{service.passengerCount}</strong></div><div className="card"><span>Precio acordado · {service.currency === 1 ? 'DOP' : 'USD'}</span><strong>{serviceMoney(service.agreedAmount, service.currency)}</strong></div><div className="card"><span>Trayectos completados</span><strong>{service.legs.filter((leg) => leg.status === 4).length} de {service.legs.length}</strong></div></div>
    {service.status === 1 && service.availableActions.includes('confirm') && <section className="card service-readiness"><div><h2>Preparar confirmación</h2><p>{completeAssignments ? 'Revisa horarios y recursos. Se comprobarán nuevamente al confirmar.' : 'Asigna conductor y vehículo a todos los trayectos antes de confirmar.'}</p></div><button type="button" className="button button-primary" disabled={!completeAssignments} onClick={() => setOperation({ kind: 'confirm', service })}>Confirmar servicio</button></section>}
    <div className="service-itinerary">{service.legs.map((leg) => <LegCard key={leg.id} leg={leg} service={service} onAction={setOperation} />)}</div>
    {!!service.historicalLegs.length && <details className="card service-history"><summary>Trayectos retirados del itinerario ({service.historicalLegs.length})</summary><p className="field-hint">Información histórica; no forma parte del progreso ni de las asignaciones actuales.</p>{service.historicalLegs.map((leg) => <LegCard key={leg.id} historical leg={leg} service={service} onAction={setOperation} />)}</details>}
    <section className="card service-account"><h2>Cuenta por cobrar</h2>{service.accountReceivableId ? <><Link className="text-button" to={'/cuentas-por-cobrar/' + service.accountReceivableId}>Consultar cuenta y registrar cobros<Icon name="chevron" /></Link><p className="field-hint">La cuenta muestra su saldo e historial reales. Su estado financiero es independiente del estado operativo del servicio.</p></> : <p className="field-hint">Este servicio todavía no tiene una cuenta por cobrar vinculada.</p>}</section>
    <div className="service-detail-footer"><span className="field-hint">Horarios de República Dominicana · America/Santo_Domingo</span>{canCancel(service, administrator) && <button type="button" className="button button-danger-outline" onClick={() => setOperation({ kind: 'cancel', service })}>Cancelar servicio</button>}</div>
    {operation && <ServiceOperationDialog operation={operation} onClose={() => setOperation(null)} onRefresh={refresh} onSaved={(value, text) => { setSaved(value); setOperation(null); setNotice(text) }} />}
  </>
}
export default function ServiceDetailPage() { const { id = '' } = useParams(); return <ServiceDetail key={id} id={id} /> }
