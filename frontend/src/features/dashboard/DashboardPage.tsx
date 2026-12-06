import { useCallback, useState } from 'react'
import { Link } from 'react-router'
import { Icon } from '../../components/Icon'
import type { IconName } from '../../components/Icon'
import { LoadingBlock, Notice } from '../../components/ui'
import { TextField } from '../../components/Fields'
import { useAuth } from '../../hooks/useAuth'
import { useResource } from '../../hooks/useResource'
import { reportingApi } from '../../services/reporting'
import type { CategoryTotal, CurrencySummary, Dashboard, StatusCount } from '../../types/reporting'
import type { OperationalStatus, ServiceCurrency } from '../../types/transport'
import { formatDate } from '../../utils/format'
import { financeMoney } from '../finance/model'
import { ReadError } from '../finance/FinanceUi'
import { statusLabels, tripLabels } from '../transport/model'
import { SelectField } from '../transport/TransportUi'
import { currencyCodes, greeting, greetingName, periodLabel, presetLabels } from '../reports/model'
import type { PeriodPreset } from '../reports/model'
import { usePeriodParams } from '../reports/usePeriodParams'
import type { PeriodState } from '../reports/usePeriodParams'
import { BarList, CashFlowChart } from './Charts'

const presets = Object.keys(presetLabels) as PeriodPreset[]
const count = (rows: StatusCount[], status: OperationalStatus) => rows.find((r) => r.status === status)?.count ?? 0
const number = (value: number) => new Intl.NumberFormat('es-DO').format(value)

export function PeriodPicker({ state, id }: { state: PeriodState; id: string }) {
  return <div className="period-picker">
    <SelectField id={id} label="Período" value={state.preset} onValue={(v) => state.setPreset(v as PeriodPreset)}>{presets.map((p) => <option key={p} value={p}>{presetLabels[p]}</option>)}</SelectField>
    {state.preset === 'custom' && <><TextField id={id + '-from'} label="Desde" type="date" value={state.period.from} onValue={(v) => state.update({ desde: v })} /><TextField id={id + '-to'} label="Hasta (inclusive)" type="date" value={state.period.to} onValue={(v) => state.update({ hasta: v })} /></>}
  </div>
}

export function CurrencySwitch({ value, onChange, label = 'Moneda' }: { value: ServiceCurrency; onChange: (value: ServiceCurrency) => void; label?: string }) {
  return <div className="currency-switch" role="group" aria-label={label}>{([1, 2] as const).map((c) => <button key={c} type="button" aria-pressed={value === c} className={value === c ? 'is-active' : ''} onClick={() => onChange(c)}>{currencyCodes[c]}</button>)}</div>
}

function Metric({ icon, label, value, note, tone = '' }: { icon: IconName; label: string; value: string; note?: string; tone?: string }) {
  return <section className={'metric-card ' + tone}><div className="metric-label"><span className="metric-icon"><Icon name={icon} /></span>{label}</div><strong>{value}</strong>{note && <p>{note}</p>}</section>
}

function Operations({ data }: { data: Dashboard }) {
  const o = data.operations
  return <section className="dashboard-section" aria-labelledby="ops-title">
    <div className="dashboard-section-heading"><div><p className="eyebrow">Operación</p><h2 id="ops-title">Servicios del período</h2></div><Link className="text-button" to="/reportes/servicios">Ver reporte de servicios</Link></div>
    <div className="ops-grid">
      <section className="ops-hero">
        <span className="ops-hero-label"><Icon name="calendar" />Servicios programados</span>
        <strong>{number(o.periodServices)}</strong>
        <p>{periodLabel({ from: data.from, to: data.to })}</p>
        <div className="ops-hero-split"><span><b>{number(count(o.periodByStatus, 1))}</b>pendientes</span><span><b>{number(count(o.periodByStatus, 5))}</b>cancelados</span></div>
      </section>
      <Metric icon="check" label="Confirmados" value={number(count(o.periodByStatus, 2))} note="Listos para operar" />
      <Metric icon="vehicle" label="En proceso" value={number(count(o.periodByStatus, 3))} note="Con trayecto iniciado" />
      <Metric icon="shield" label="Completados" value={number(count(o.periodByStatus, 4))} note="Itinerario finalizado" tone="is-positive" />
    </div>
    <dl className="snapshot-strip" aria-label="Situación actual">
      <div><dt>Pendientes actuales</dt><dd>{number(count(o.currentByStatus, 1))}</dd></div>
      <div><dt>En proceso actuales</dt><dd>{number(count(o.currentByStatus, 3))}</dd></div>
      <div><dt>Próximos trayectos</dt><dd>{number(o.upcomingLegs)}</dd></div>
      <div><dt>Clientes activos</dt><dd>{number(o.activeCustomers)}</dd></div>
      <div><dt>Conductores activos</dt><dd>{number(o.activeDrivers)}</dd></div>
      <div><dt>Vehículos activos</dt><dd>{number(o.activeVehicles)}</dd></div>
    </dl>
  </section>
}

function Finance({ summary, currency, onCurrency }: { summary: CurrencySummary; currency: ServiceCurrency; onCurrency: (c: ServiceCurrency) => void }) {
  const money = (v: number) => financeMoney(v, currency)
  return <section className="dashboard-section" aria-labelledby="finance-title">
    <div className="dashboard-section-heading"><div><p className="eyebrow">Finanzas</p><h2 id="finance-title">Efectivo y obligaciones</h2></div><CurrencySwitch value={currency} onChange={onCurrency} label="Moneda de los indicadores financieros" /></div>
    <div className="finance-kpis">
      <Metric icon="moneyIn" label="Ingresos" value={money(summary.income)} note="Dinero recibido en el período" />
      <Metric icon="moneyOut" label="Gastos" value={money(summary.expense)} note="Dinero desembolsado en el período" />
      <section className={'net-card ' + (summary.netCashFlow < 0 ? 'is-negative' : '')}><span>Flujo neto del período</span><strong>{money(summary.netCashFlow)}</strong><p>Ingresos menos gastos registrados. No equivale a utilidad contable.</p></section>
      <section className="balance-card"><div className="metric-label"><span className="metric-icon"><Icon name="wallet" /></span>Por cobrar</div><strong>{money(summary.receivableOutstanding)}</strong>
        <p className={summary.receivableOverdue > 0 ? 'finance-overdue' : ''}>{summary.receivableOverdue > 0 && <Icon name="alert" />}{summary.overdueReceivables ? `${money(summary.receivableOverdue)} vencido · ${summary.overdueReceivables} ${summary.overdueReceivables === 1 ? 'cuenta' : 'cuentas'}` : 'Sin saldos vencidos'}</p>
        <Link className="text-button" to="/reportes/cuentas-por-cobrar">Ver cuentas por cobrar</Link></section>
      <section className="balance-card"><div className="metric-label"><span className="metric-icon"><Icon name="wallet" /></span>Por pagar</div><strong>{money(summary.payableOutstanding)}</strong>
        <p className={summary.payableOverdue > 0 ? 'finance-overdue' : ''}>{summary.payableOverdue > 0 && <Icon name="alert" />}{summary.overduePayables ? `${money(summary.payableOverdue)} vencido · ${summary.overduePayables} ${summary.overduePayables === 1 ? 'cuenta' : 'cuentas'}` : 'Sin saldos vencidos'}</p>
        <Link className="text-button" to="/reportes/cuentas-por-pagar">Ver cuentas por pagar</Link></section>
    </div>
    <p className="field-hint">Saldos actuales en {currencyCodes[currency]}, sin conversión entre monedas. Los ingresos y gastos corresponden al período seleccionado.</p>
  </section>
}

function categoryRows(items: CategoryTotal[], currency: ServiceCurrency) {
  const rows = items.filter((c) => c.currency === currency).sort((a, b) => b.amount - a.amount)
  const top = rows.slice(0, 5).map((c) => ({ key: c.categoryId, label: c.categoryName, value: c.amount, display: financeMoney(c.amount, currency) }))
  const rest = rows.slice(5).reduce((sum, c) => sum + Math.round(c.amount * 100), 0) / 100
  return rest > 0 ? [...top, { key: 'otras', label: `Otras (${rows.length - 5})`, value: rest, display: financeMoney(rest, currency), muted: true }] : top
}

function Charts({ data, currency }: { data: Dashboard; currency: ServiceCurrency }) {
  const series = data.cashFlow.find((s) => s.currency === currency)?.points ?? []
  const statuses = ([1, 2, 3, 4, 5] as const).map((s) => ({ key: String(s), label: statusLabels[s], value: count(data.operations.periodByStatus, s), display: number(count(data.operations.periodByStatus, s)), muted: s === 5 }))
  return <section className="dashboard-section" aria-labelledby="charts-title">
    <h2 id="charts-title" className="sr-only">Gráficos</h2>
    <div className="charts-grid">
      <section className="card chart-card chart-card-wide"><div className="chart-heading"><div><h3>Ingresos y gastos</h3><p>{data.granularity === 1 ? 'Por día' : 'Por mes'} · {currencyCodes[currency]}</p></div><Link className="text-button" to="/reportes/flujo-de-efectivo">Ver flujo de efectivo</Link></div><CashFlowChart points={series} granularity={data.granularity} currency={currency} /></section>
      <section className="card chart-card"><div className="chart-heading"><div><h3>Servicios por estado</h3><p>Programados en el período</p></div></div><BarList rows={statuses} label="Servicios por estado" empty="No hay servicios programados en este período." /></section>
      <section className="card chart-card"><div className="chart-heading"><div><h3>Gastos por categoría</h3><p>Vigentes · {currencyCodes[currency]}</p></div></div><BarList rows={categoryRows(data.expensesByCategory, currency)} label="Gastos por categoría" empty={`Sin gastos en ${currencyCodes[currency]} durante el período.`} /></section>
    </div>
  </section>
}

function Activity({ data, currency }: { data: Dashboard; currency: ServiceCurrency }) {
  const movements = data.recentMovements.filter((m) => m.currency === currency)
  return <section className="dashboard-section" aria-labelledby="activity-title">
    <div className="dashboard-section-heading"><div><p className="eyebrow">Actividad</p><h2 id="activity-title">Lo más reciente</h2></div></div>
    <div className="activity-grid">
      <section className="card activity-card"><h3><Icon name="calendar" />Próximos trayectos</h3>{data.upcomingLegs.length ? <ol>{data.upcomingLegs.map((l) => <li key={l.serviceId + l.legType}><Link to={'/servicios/' + l.serviceId}><span className="activity-date">{formatDate(l.departureAt, true)}</span><strong>{l.origin} → {l.destination}</strong><small>{l.serviceCode} · {l.legType === 1 ? 'Ida' : 'Regreso'} · {statusLabels[l.status]}</small></Link></li>)}</ol> : <p className="activity-empty">No hay trayectos programados próximamente.</p>}</section>
      <section className="card activity-card"><h3><Icon name="vehicle" />Servicios recientes</h3>{data.recentServices.length ? <ol>{data.recentServices.map((s) => <li key={s.id}><Link to={'/servicios/' + s.id}><span className={'status-badge operational-status-' + s.status}><span aria-hidden="true" />{statusLabels[s.status]}</span><strong>{s.code} · {s.customerName}</strong><small>{tripLabels[s.tripType]} · {formatDate(s.scheduledAt)} · {financeMoney(s.agreedAmount, s.currency)}</small></Link></li>)}</ol> : <p className="activity-empty">Aún no hay servicios registrados.</p>}</section>
      <section className="card activity-card"><h3><Icon name="wallet" />Movimientos recientes · {currencyCodes[currency]}</h3>{movements.length ? <ol>{movements.map((m) => <li key={m.type + m.id}><Link to={(m.type === 1 ? '/ingresos/' : '/gastos/') + m.id}><span className={'movement-amount ' + (m.type === 1 ? 'is-in' : 'is-out')}>{m.type === 1 ? '+ ' : '− '}{financeMoney(m.amount, m.currency)}</span><strong>{m.description}</strong><small>{formatDate(m.occurredAt)}{m.categoryName ? ' · ' + m.categoryName : ''}{m.serviceCode ? ' · ' + m.serviceCode : ''}</small></Link></li>)}</ol> : <p className="activity-empty">Sin movimientos vigentes en {currencyCodes[currency]}.</p>}</section>
    </div>
  </section>
}

export default function DashboardPage() {
  const user = useAuth().user!
  const state = usePeriodParams()
  const [revision, setRevision] = useState(0)
  const currency: ServiceCurrency = state.params.get('moneda') === '2' ? 2 : 1
  const { from, to } = state.period
  const load = useCallback((signal: AbortSignal) => reportingApi.dashboard({ from, to }, signal), [from, to])
  const result = useResource(`${from}|${to}|${revision}`, load, state.valid)
  const name = greetingName(user.displayName)
  const summary = result.data?.finance.find((f) => f.currency === currency)
  return <div className="dashboard">
    <header className="dashboard-header">
      <div><p className="eyebrow">Panel principal</p><h1>{greeting()}{name ? ', ' + name : ''}.</h1><p className="page-description">Así va Los Sureños Tours: operación, efectivo y obligaciones en un solo lugar.</p></div>
      <div className="dashboard-actions"><PeriodPicker state={state} id="dashboard-period" /><Link to="/servicios/nuevo" className="button button-primary"><Icon name="plus" />Registrar servicio</Link></div>
    </header>
    {!state.valid ? <Notice>Revisa el período: indica fechas válidas, con el inicio antes del final y un máximo de tres años.</Notice>
      : result.loading ? <LoadingBlock label="Preparando indicadores…" />
      : result.error || !result.data || !summary ? <ReadError message={result.error || 'No fue posible preparar los indicadores.'} retry={() => setRevision((n) => n + 1)} />
      : <>
        <Operations data={result.data} />
        <Finance summary={summary} currency={currency} onCurrency={(c) => state.update({ moneda: c === 2 ? '2' : '' })} />
        <Charts data={result.data} currency={currency} />
        <Activity data={result.data} currency={currency} />
        <p className="dashboard-footnote">Calculado por el servidor el {formatDate(result.data.generatedAt, true)} · Fechas de República Dominicana.</p>
      </>}
  </div>
}
