import { useId, useState } from 'react'
import type { KeyboardEvent, PointerEvent } from 'react'
import type { CashFlowPoint, Granularity } from '../../types/reporting'
import type { ServiceCurrency } from '../../types/transport'
import { financeMoney } from '../finance/model'
import { calendarDay, compactMoney, niceMax, seriesColors } from '../reports/model'

const W = 640, H = 248, M = { top: 16, right: 16, bottom: 34, left: 68 }
const plotW = W - M.left - M.right, plotH = H - M.top - M.bottom

export function CashFlowChart({ points, granularity, currency }: { points: CashFlowPoint[]; granularity: Granularity; currency: ServiceCurrency }) {
  const [active, setActive] = useState<number | null>(null)
  const titleId = useId()
  const month = granularity === 2
  const max = niceMax(Math.max(0, ...points.flatMap((p) => [p.income, p.expense])))
  const x = (i: number) => M.left + (points.length <= 1 ? plotW / 2 : i / (points.length - 1) * plotW)
  const y = (v: number) => M.top + plotH - v / max * plotH
  const line = (key: 'income' | 'expense') => points.map((p, i) => `${i ? 'L' : 'M'}${x(i).toFixed(1)},${y(p[key]).toFixed(1)}`).join('')
  const ticks = [0, 0.25, 0.5, 0.75, 1].map((t) => t * max)
  const labelEvery = Math.max(1, Math.ceil(points.length / 6))
  const empty = points.every((p) => p.income === 0 && p.expense === 0)
  const point = active === null ? null : points[active]

  function pick(event: PointerEvent<SVGSVGElement>) {
    const box = event.currentTarget.getBoundingClientRect()
    if (!box.width || !points.length) return
    const plotX = (event.clientX - box.left) / box.width * W - M.left
    setActive(Math.min(points.length - 1, Math.max(0, Math.round(plotX / plotW * (points.length - 1)))))
  }
  function keys(event: KeyboardEvent<SVGSVGElement>) {
    if (!points.length) return
    if (event.key === 'ArrowRight' || event.key === 'ArrowLeft') {
      event.preventDefault()
      setActive((current) => Math.min(points.length - 1, Math.max(0, (current ?? (event.key === 'ArrowRight' ? -1 : points.length)) + (event.key === 'ArrowRight' ? 1 : -1))))
    }
    if (event.key === 'Escape') setActive(null)
  }

  return <div className="chart-frame">
    <ul className="chart-legend" aria-label="Series">
      <li><span className="legend-line" style={{ background: seriesColors.income }} />Ingresos</li>
      <li><span className="legend-line" style={{ background: seriesColors.expense }} />Gastos</li>
    </ul>
    <div className="chart-plot">
      <svg viewBox={`0 0 ${W} ${H}`} role="img" aria-labelledby={titleId} tabIndex={0} onPointerMove={pick} onPointerLeave={() => setActive(null)} onKeyDown={keys} onBlur={() => setActive(null)}>
        <title id={titleId}>{`Ingresos y gastos ${month ? 'mensuales' : 'diarios'} en ${currency === 1 ? 'DOP' : 'USD'}. Usa las flechas para recorrer los valores.`}</title>
        {ticks.map((t) => <g key={t} className="chart-grid"><line x1={M.left} x2={W - M.right} y1={y(t)} y2={y(t)} /><text x={M.left - 10} y={y(t)} dy="0.32em" textAnchor="end">{compactMoney(t, currency)}</text></g>)}
        {points.map((p, i) => i % labelEvery === 0 || i === points.length - 1 ? <text key={p.start} className="chart-axis" x={x(i)} y={H - 10} textAnchor={i === 0 ? 'start' : i === points.length - 1 ? 'end' : 'middle'}>{calendarDay(p.start, month)}</text> : null)}
        {!empty && <><path d={line('expense')} className="chart-line" stroke={seriesColors.expense} /><path d={line('income')} className="chart-line" stroke={seriesColors.income} /></>}
        {point && active !== null && <g aria-hidden="true">
          <line className="chart-crosshair" x1={x(active)} x2={x(active)} y1={M.top} y2={M.top + plotH} />
          <circle cx={x(active)} cy={y(point.expense)} r={4.5} fill={seriesColors.expense} className="chart-dot" />
          <circle cx={x(active)} cy={y(point.income)} r={4.5} fill={seriesColors.income} className="chart-dot" />
        </g>}
      </svg>
      {empty && <p className="chart-empty">Sin movimientos vigentes en este período.</p>}
      {point && active !== null && <div className={'chart-tooltip' + (active > points.length / 2 ? ' is-left' : '')} style={{ left: `${x(active) / W * 100}%` }} role="status">
        <strong>{month ? calendarDay(point.start, true) : calendarDay(point.start)}</strong>
        <span><i style={{ background: seriesColors.income }} /><b>{financeMoney(point.income, currency)}</b>Ingresos</span>
        <span><i style={{ background: seriesColors.expense }} /><b>{financeMoney(point.expense, currency)}</b>Gastos</span>
      </div>}
    </div>
    <details className="chart-table">
      <summary>Ver datos en tabla</summary>
      <div className="table-scroll" tabIndex={0} role="region" aria-label="Ingresos y gastos por fecha"><table><thead><tr><th scope="col">{month ? 'Mes' : 'Día'}</th><th scope="col">Ingresos</th><th scope="col">Gastos</th><th scope="col">Flujo neto</th></tr></thead>
        <tbody>{points.map((p) => <tr key={p.start}><td>{calendarDay(p.start, month)}</td><td>{financeMoney(p.income, currency)}</td><td>{financeMoney(p.expense, currency)}</td><td>{financeMoney(p.income - p.expense, currency)}</td></tr>)}</tbody></table></div>
    </details>
  </div>
}

export interface BarRow { key: string; label: string; value: number; display: string; muted?: boolean }

// Single-hue magnitude bars with the value always visible beside the bar.
export function BarList({ rows, label, empty }: { rows: BarRow[]; label: string; empty: string }) {
  const max = Math.max(0, ...rows.map((r) => r.value))
  if (!rows.length || max === 0) return <p className="chart-empty chart-empty-inline">{empty}</p>
  return <ul className="bar-list" aria-label={label}>
    {rows.map((r) => <li key={r.key} title={`${r.label}: ${r.display}`}>
      <span className="bar-label">{r.label}</span>
      <span className="bar-track" aria-hidden="true"><span className={'bar-fill' + (r.muted ? ' is-muted' : '')} style={{ width: `${Math.max(r.value > 0 ? 2 : 0, r.value / max * 100)}%` }} /></span>
      <span className="bar-value">{r.display}</span>
    </li>)}
  </ul>
}
