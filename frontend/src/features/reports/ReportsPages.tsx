import { useCallback, useEffect, useState } from 'react'
import type { ReactNode } from 'react'
import { Link, NavLink, useSearchParams } from 'react-router'
import { TextField } from '../../components/Fields'
import { Icon } from '../../components/Icon'
import { EmptyState, LoadingBlock, Notice, PageHeading } from '../../components/ui'
import { useResource, useSettled } from '../../hooks/useResource'
import { reportingApi } from '../../services/reporting'
import type { FinancialStatus } from '../../types/finance'
import type { AccountReport, AccountReportQuery, CashFlowQuery, CashFlowReport, MovementType, ServiceReport, ServiceReportQuery } from '../../types/reporting'
import type { OperationalStatus, ServiceCurrency } from '../../types/transport'
import { calendarLabel, financeMoney, financialLabels, paymentLabels } from '../finance/model'
import { FinancialBadge, FinancePagination, ReadError } from '../finance/FinanceUi'
import { statusLabels, tripLabels } from '../transport/model'
import { SelectField } from '../transport/TransportUi'
import { CurrencySwitch, PeriodPicker } from '../dashboard/DashboardPage'
import { PAGE_SIZE, currencyCodes, movementLabels, periodLabel, reportTabs, shortDate } from './model'
import { usePeriodParams } from './usePeriodParams'

function ReportShell({ title, description, children }: { title: string; description: string; children: ReactNode }) {
  return <div className="reports">
    <PageHeading eyebrow="Reportes" title={title} description={description} />
    <nav className="report-tabs" aria-label="Reportes disponibles">{reportTabs.map((t) => <NavLink key={t.to} to={t.to} className={({ isActive }) => isActive ? 'is-active' : ''}><Icon name={t.icon} />{t.label}</NavLink>)}</nav>
    {children}
  </div>
}

// URL-backed filters: every view can be shared, reloaded and captured as evidence.
function useReportParams() {
  const [params, setParams] = useSearchParams()
  const page = Math.max(1, Math.min(100000, Number.parseInt(params.get('pagina') ?? '1', 10) || 1))
  const set = (key: string, value: string) => setParams((p) => { const n = new URLSearchParams(p); if (value) n.set(key, value); else n.delete(key); n.delete('pagina'); return n }, { replace: true })
  const setPage = useCallback((value: number) => setParams((p) => { const n = new URLSearchParams(p); n.set('pagina', String(value)); return n }), [setParams])
  const [search, setSearch] = useState(params.get('buscar') ?? '')
  const settled = useSettled(search)
  const current = params.get('buscar') ?? ''
  useEffect(() => { if (settled && search.trim() !== current) setParams((p) => { const n = new URLSearchParams(p); if (search.trim()) n.set('buscar', search.trim()); else n.delete('buscar'); n.delete('pagina'); return n }, { replace: true }) }, [settled, search, current, setParams])
  const currency = params.get('moneda') === '1' || params.get('moneda') === '2' ? Number(params.get('moneda')) as ServiceCurrency : undefined
  return { params, page, set, setPage, search, setSearch, query: current || undefined, currency, clear: () => { setSearch(''); setParams({}, { replace: true }) } }
}
function usePages(page: number, total: number | undefined, setPage: (n: number) => void) {
  const max = Math.max(1, Math.ceil((total ?? 0) / PAGE_SIZE))
  useEffect(() => { if (total !== undefined && page > max) setPage(max) }, [page, total, max, setPage])
  return max
}
function Results<T>({ result, empty, retry, children }: { result: { data: T | null; error: string; loading: boolean }; empty: (data: T) => boolean; retry: () => void; children: (data: T) => ReactNode }) {
  if (result.loading) return <LoadingBlock label="Consultando el reporte…" />
  if (result.error || !result.data) return <ReadError message={result.error || 'No fue posible consultar el reporte.'} retry={retry} />
  if (empty(result.data)) return <EmptyState title="No hay resultados para estos filtros" description="Ajusta el período, la moneda o la búsqueda para ampliar el reporte." />
  return <>{children(result.data)}</>
}
const SearchField = ({ id, label, state }: { id: string; label: string; state: ReturnType<typeof useReportParams> }) =>
  <div className="report-search"><TextField id={id} label={label} type="search" maxLength={254} value={state.search} onValue={state.setSearch} /></div>
const CurrencyFilter = ({ id, state }: { id: string; state: ReturnType<typeof useReportParams> }) =>
  <SelectField id={id} label="Moneda" value={state.params.get('moneda') ?? ''} onValue={(v) => state.set('moneda', v)}><option value="">Todas · totales separados</option><option value="1">DOP</option><option value="2">USD</option></SelectField>
const Clear = ({ state }: { state: ReturnType<typeof useReportParams> }) => <button type="button" className="text-button report-clear" onClick={state.clear}>Limpiar filtros</button>

export function ServicesReportPage() {
  const state = useReportParams(), period = usePeriodParams(), [revision, setRevision] = useState(0)
  const status = Number(state.params.get('estado')) as OperationalStatus
  const query = { page: state.page, pageSize: PAGE_SIZE, search: state.query, status: status >= 1 && status <= 5 ? status : undefined, currency: state.currency, from: period.period.from, to: period.period.to }
  const serialized = JSON.stringify(query)
  const load = useCallback((signal: AbortSignal) => reportingApi.services(JSON.parse(serialized) as ServiceReportQuery, signal), [serialized])
  const result = useResource<ServiceReport>(serialized + '|' + revision, load, period.valid)
  const max = usePages(state.page, result.data?.totalCount, state.setPage)
  return <ReportShell title="Reporte de servicios" description="Servicios por fecha programada de salida. Un viaje de ida y vuelta cuenta como un solo servicio.">
    <section className="card report-filters"><SearchField id="report-service-search" label="Buscar código o cliente" state={state} /><PeriodPicker state={period} id="report-service-period" />
      <SelectField id="report-service-status" label="Estado" value={state.params.get('estado') ?? ''} onValue={(v) => state.set('estado', v)}><option value="">Todos los estados</option>{([1, 2, 3, 4, 5] as const).map((s) => <option key={s} value={s}>{statusLabels[s]}</option>)}</SelectField>
      <CurrencyFilter id="report-service-currency" state={state} /><Clear state={state} /></section>
    {!period.valid ? <Notice>Revisa el período: fechas válidas, inicio antes del final y un máximo de tres años.</Notice> : <Results result={result} retry={() => setRevision((n) => n + 1)} empty={(d) => d.totalCount === 0}>{(d) => <>
      <div className="report-totals" aria-label="Totales del conjunto filtrado">{d.totals.map((t) => <section key={t.currency} className="report-total-card"><span>{currencyCodes[t.currency]} · {t.count} {t.count === 1 ? 'servicio' : 'servicios'}</span><strong>{financeMoney(t.agreedAmount, t.currency)}</strong><p>Importe acordado sin cancelados{t.cancelledCount ? ` · ${t.cancelledCount} cancelado${t.cancelledCount === 1 ? '' : 's'}` : ''}</p></section>)}<p className="report-scope">{periodLabel(period.period)}</p></div>
      <section className="card report-table-card"><div className="table-scroll" role="region" aria-label="Servicios del reporte" tabIndex={0}><table className="report-table"><thead><tr><th scope="col">Código</th><th scope="col">Cliente</th><th scope="col">Tipo de viaje</th><th scope="col">Fecha programada</th><th scope="col">Estado</th><th scope="col" className="is-number">Importe acordado</th><th scope="col">Moneda</th></tr></thead>
        <tbody>{d.items.map((s) => <tr key={s.id} className={s.status === 5 ? 'is-cancelled' : ''}><td><Link className="report-link" to={'/servicios/' + s.id}>{s.code}</Link></td><td>{s.customerName}</td><td>{tripLabels[s.tripType]}</td><td className="is-date">{shortDate(s.scheduledAt)}</td><td><span className={'status-badge operational-status-' + s.status}><span aria-hidden="true" />{statusLabels[s.status]}</span></td><td className="is-number">{financeMoney(s.agreedAmount, s.currency)}</td><td>{currencyCodes[s.currency]}</td></tr>)}</tbody></table></div>
        <FinancePagination page={state.page} max={max} total={d.totalCount} count={d.items.length} busy={result.loading} onPage={state.setPage} label="servicios" /></section></>}</Results>}
  </ReportShell>
}

export function CashFlowReportPage() {
  const state = useReportParams(), period = usePeriodParams(), [revision, setRevision] = useState(0)
  const currency: ServiceCurrency = state.currency ?? 1
  const type = state.params.get('tipo') === '1' || state.params.get('tipo') === '2' ? Number(state.params.get('tipo')) as MovementType : undefined
  const query = { currency, from: period.period.from, to: period.period.to, page: state.page, pageSize: PAGE_SIZE, search: state.query, type }
  const serialized = JSON.stringify(query)
  const load = useCallback((signal: AbortSignal) => reportingApi.cashFlow(JSON.parse(serialized) as CashFlowQuery, signal), [serialized])
  const result = useResource<CashFlowReport>(serialized + '|' + revision, load, period.valid)
  const max = usePages(state.page, result.data?.totalCount, state.setPage)
  return <ReportShell title="Flujo de efectivo" description="Dinero recibido y desembolsado según los movimientos vigentes. Muestra el flujo registrado, no la utilidad contable.">
    <section className="card report-filters"><div className="report-currency"><span className="report-filter-label">Moneda</span><CurrencySwitch value={currency} onChange={(c) => state.set('moneda', String(c))} label="Moneda del flujo de efectivo" /></div><PeriodPicker state={period} id="report-cash-period" />
      <SelectField id="report-cash-type" label="Movimiento" value={state.params.get('tipo') ?? ''} onValue={(v) => state.set('tipo', v)}><option value="">Ingresos y gastos</option><option value="1">Solo ingresos</option><option value="2">Solo gastos</option></SelectField>
      <SearchField id="report-cash-search" label="Buscar descripción, servicio o categoría" state={state} /><Clear state={state} /></section>
    {!period.valid ? <Notice>Revisa el período: fechas válidas, inicio antes del final y un máximo de tres años.</Notice> : <Results result={result} retry={() => setRevision((n) => n + 1)} empty={() => false}>{(d) => <>
      <div className="cash-summary" aria-label="Totales del conjunto filtrado">
        <section><span>Ingresos · {d.incomeCount}</span><strong className="is-in">{financeMoney(d.income, d.currency)}</strong></section>
        <span className="cash-operator" aria-hidden="true">−</span>
        <section><span>Gastos · {d.expenseCount}</span><strong className="is-out">{financeMoney(d.expense, d.currency)}</strong></section>
        <span className="cash-operator" aria-hidden="true">=</span>
        <section className={'cash-net ' + (d.netCashFlow < 0 ? 'is-negative' : '')}><span>Flujo neto · {currencyCodes[d.currency]}</span><strong>{financeMoney(d.netCashFlow, d.currency)}</strong></section>
        <p className="report-scope">{periodLabel({ from: d.from, to: d.to })} · movimientos anulados excluidos</p>
      </div>
      <section className="card report-table-card">{d.items.length === 0 ? <EmptyState title="Sin movimientos en este período" description={`No hay movimientos vigentes en ${currencyCodes[d.currency]} con estos filtros.`} /> : <div className="table-scroll" role="region" aria-label="Detalle de movimientos" tabIndex={0}><table className="report-table"><thead><tr><th scope="col">Fecha</th><th scope="col">Tipo</th><th scope="col">Descripción</th><th scope="col">Categoría / servicio</th><th scope="col">Método</th><th scope="col" className="is-number">Importe</th></tr></thead>
        <tbody>{d.items.map((m) => <tr key={m.type + m.id}><td className="is-date">{shortDate(m.occurredAt)}</td><td><span className={'movement-tag ' + (m.type === 1 ? 'is-in' : 'is-out')}>{movementLabels[m.type]}</span></td><td><Link className="report-link" to={(m.type === 1 ? '/ingresos/' : '/gastos/') + m.id}>{m.description}</Link>{m.accountId && <small className="report-sub">{m.type === 1 ? 'Cobro de cuenta' : 'Pago de cuenta'}</small>}</td><td>{m.categoryName ?? '—'}{m.serviceId && <small className="report-sub"><Link to={'/servicios/' + m.serviceId}>{m.serviceCode ?? 'Servicio'}</Link></small>}</td><td>{paymentLabels[m.paymentMethod]}</td><td className={'is-number ' + (m.type === 1 ? 'is-in' : 'is-out')}>{m.type === 1 ? '+ ' : '− '}{financeMoney(m.amount, d.currency)}</td></tr>)}</tbody></table></div>}
        <FinancePagination page={state.page} max={max} total={d.totalCount} count={d.items.length} busy={result.loading} onPage={state.setPage} label="movimientos" /></section></>}</Results>}
  </ReportShell>
}

export function AccountsReportPage({ kind }: { kind: 'receivables' | 'payables' }) {
  const state = useReportParams(), [revision, setRevision] = useState(0), receivable = kind === 'receivables'
  const status = Number(state.params.get('estado')) as FinancialStatus
  const overdue = state.params.get('vencidas')
  const dueFrom = state.params.get('desde') ?? '', dueTo = state.params.get('hasta') ?? ''
  const valid = !dueFrom || !dueTo || dueFrom <= dueTo
  const query = { page: state.page, pageSize: PAGE_SIZE, search: state.query, currency: state.currency, status: status >= 1 && status <= 4 ? status : undefined, overdue: overdue === 'si' ? true : overdue === 'no' ? false : undefined, dueFrom: dueFrom || undefined, dueTo: dueTo || undefined }
  const serialized = JSON.stringify(query)
  const load = useCallback((signal: AbortSignal) => reportingApi.accounts(kind, JSON.parse(serialized) as AccountReportQuery, signal), [serialized, kind])
  const result = useResource<AccountReport>(kind + serialized + '|' + revision, load, valid)
  const max = usePages(state.page, result.data?.totalCount, state.setPage)
  const base = receivable ? '/cuentas-por-cobrar/' : '/cuentas-por-pagar/'
  return <ReportShell title={receivable ? 'Cuentas por cobrar' : 'Cuentas por pagar'} description={receivable ? 'Saldos pendientes de clientes, derivados de los cobros vigentes.' : 'Obligaciones de la empresa y su saldo, derivado de los pagos vigentes.'}>
    <section className="card report-filters"><SearchField id={'report-' + kind + '-search'} label={receivable ? 'Buscar cliente o servicio' : 'Buscar acreedor, concepto o servicio'} state={state} /><CurrencyFilter id={'report-' + kind + '-currency'} state={state} />
      <SelectField id={'report-' + kind + '-status'} label="Estado financiero" value={state.params.get('estado') ?? ''} onValue={(v) => state.set('estado', v)}><option value="">Todos los estados</option>{([1, 2, 3, 4] as const).map((s) => <option key={s} value={s}>{financialLabels[s]}</option>)}</SelectField>
      <SelectField id={'report-' + kind + '-overdue'} label="Vencimiento" value={overdue ?? ''} onValue={(v) => state.set('vencidas', v)}><option value="">Todas</option><option value="si">Vencidas con saldo</option><option value="no">No vencidas</option></SelectField>
      <TextField id={'report-' + kind + '-from'} label="Vence desde" type="date" value={dueFrom} onValue={(v) => state.set('desde', v)} /><TextField id={'report-' + kind + '-to'} label="Vence hasta" type="date" value={dueTo} onValue={(v) => state.set('hasta', v)} /><Clear state={state} /></section>
    {!valid ? <Notice>Revisa las fechas de vencimiento: el inicio no puede ser posterior al final.</Notice> : <Results result={result} retry={() => setRevision((n) => n + 1)} empty={(d) => d.totalCount === 0}>{(d) => <>
      <div className="report-totals" aria-label="Totales del conjunto filtrado">{d.totals.length ? d.totals.map((t) => <section key={t.currency} className="report-total-card report-balance"><span>{currencyCodes[t.currency]} · {t.count} {t.count === 1 ? 'cuenta vigente' : 'cuentas vigentes'}</span><strong>{financeMoney(t.outstandingBalance, t.currency)}</strong><dl><div><dt>Original</dt><dd>{financeMoney(t.originalAmount, t.currency)}</dd></div><div><dt>{receivable ? 'Cobrado' : 'Pagado'}</dt><dd>{financeMoney(t.totalPaid, t.currency)}</dd></div><div><dt>Vencido</dt><dd className={t.overdueBalance > 0 ? 'finance-overdue' : ''}>{financeMoney(t.overdueBalance, t.currency)}</dd></div></dl></section>) : <p className="report-scope">Solo hay cuentas anuladas en este conjunto; no suman saldo.</p>}</div>
      <section className="card report-table-card"><div className="table-scroll" role="region" aria-label={receivable ? 'Cuentas por cobrar del reporte' : 'Cuentas por pagar del reporte'} tabIndex={0}><table className="report-table"><thead><tr><th scope="col">{receivable ? 'Cliente' : 'Acreedor'}</th><th scope="col">{receivable ? 'Servicio' : 'Concepto'}</th><th scope="col" className="is-number">Original</th><th scope="col" className="is-number">{receivable ? 'Cobrado' : 'Pagado'}</th><th scope="col" className="is-number">Saldo</th><th scope="col">Vencimiento</th><th scope="col">Estado</th><th scope="col">Moneda</th></tr></thead>
        <tbody>{d.items.map((a) => <tr key={a.id} className={a.status === 4 ? 'is-cancelled' : ''}><td><Link className="report-link" to={base + a.id}>{a.counterparty}</Link></td><td>{receivable ? (a.serviceId ? <Link to={'/servicios/' + a.serviceId}>{a.serviceCode}</Link> : '—') : <>{a.concept}{a.serviceId && <small className="report-sub"><Link to={'/servicios/' + a.serviceId}>{a.serviceCode ?? 'Servicio'}</Link></small>}</>}</td><td className="is-number">{financeMoney(a.originalAmount, a.currency)}</td><td className="is-number">{financeMoney(a.totalPaid, a.currency)}</td><td className="is-number"><strong>{financeMoney(a.outstandingBalance, a.currency)}</strong></td><td className={'is-date ' + (a.isOverdue ? 'finance-overdue' : '')}>{a.isOverdue && <Icon name="alert" />}{a.dueDate ? shortDate(a.dueDate + 'T12:00:00Z', false) : calendarLabel(a.dueDate)}</td><td><FinancialBadge status={a.status} /></td><td>{currencyCodes[a.currency]}</td></tr>)}</tbody></table></div>
        <FinancePagination page={state.page} max={max} total={d.totalCount} count={d.items.length} busy={result.loading} onPage={state.setPage} label="cuentas" /></section></>}</Results>}
  </ReportShell>
}
