import { useRef, useState } from 'react'
import type { FormEvent } from 'react'
import { Link, useLocation, useNavigate } from 'react-router'
import { Icon } from '../../components/Icon'
import { Notice, PageHeading, Spinner } from '../../components/ui'
import { financeApi } from '../../services/finance'
import type { MovementKind } from '../../types/finance'
import { WriteFeedback } from './FinanceUi'
import { emptyMoney, financeDefinitions, movementBody, safeFinanceReturn, validateMoney } from './model'
import { MoneyFields } from './MoneyFields'
import { ReferencePicker } from './ReferencePicker'
import { useFinancialWrite } from './useFinance'

export default function FinanceFormPage({ kind }: { kind: MovementKind | 'payable' }) {
  const definition = financeDefinitions[kind === 'payable' ? 'payables' : kind], navigate = useNavigate(), location = useLocation()
  const returnTo = safeFinanceReturn((location.state as { returnTo?: unknown } | null)?.returnTo, definition.base)
  const [values, setValues] = useState(emptyMoney), [errors, setErrors] = useState<Record<string, string>>({}), writer = useFinancialWrite(), form = useRef<HTMLFormElement>(null)
  async function submit(e: FormEvent) {
    e.preventDefault(); const invalid = validateMoney(values, kind); setErrors(invalid)
    if (Object.keys(invalid).length) { queueMicrotask(() => form.current?.querySelector<HTMLElement>('[aria-invalid="true"]')?.focus()); return }
    const body = movementBody(values)
    const response = await writer.run(() => kind === 'payable' ? financeApi.createPayable({ creditorName: values.creditorName.trim(), description: values.description.trim(), amount: body.amount, currency: body.currency, dueDate: values.dueDate || null, transportServiceId: values.serviceId || null })
      : kind === 'incomes' ? financeApi.createIncome(body) : financeApi.createExpense({ ...body, expenseCategoryId: values.categoryId, transportServiceId: values.serviceId || null }))
    const id = kind === 'payable' ? response?.account?.id : response?.movement?.id
    if (id) navigate(definition.base + '/' + id, { replace: true, state: { returnTo, notice: kind === 'payable' ? 'La obligación se registró. No se generó un gasto.' : 'El movimiento se registró correctamente.' } })
  }
  return <><Link className="back-link" to={returnTo} onClick={(e) => { if (writer.busy) e.preventDefault() }}>Volver a {definition.title.toLowerCase()}</Link><PageHeading eyebrow="Finanzas · Registro" title={definition.create} description={kind === 'payable' ? 'Registra una obligación sin generar un desembolso.' : 'Registra una operación de dinero con su información y moneda.'} /><div className="finance-form-layout"><form className="card finance-form" noValidate ref={form} onSubmit={(e) => { void submit(e) }}><div className="finance-section-title"><Icon name={definition.icon} /><h2>{kind === 'payable' ? 'Información de la obligación' : 'Información del movimiento'}</h2></div><MoneyFields values={values} onChange={(value) => { setValues(value); setErrors({}) }} errors={errors} busy={writer.busy} expense={kind === 'expenses'} obligation={kind === 'payable'} />{kind !== 'incomes' && <ReferencePicker type="service" id="finance-service" value={values.serviceId} label={values.serviceName} disabled={writer.busy} onChange={(id, name) => setValues((current) => ({ ...current, serviceId: id, serviceName: name }))} />}<WriteFeedback writer={writer} history={definition.base} /><div className="dialog-actions"><Link to={returnTo} className={'button button-secondary ' + (writer.busy ? 'is-disabled' : '')} aria-disabled={writer.busy} onClick={(e) => { if (writer.busy) e.preventDefault() }}>Cancelar</Link><button className="button button-primary" type="submit" disabled={writer.busy || writer.uncertain}>{writer.busy ? <><Spinner />Guardando…</> : kind === 'payable' ? 'Registrar obligación' : 'Registrar ' + definition.singular}</button></div></form><aside className="card finance-guidance"><Icon name="shield" /><h2>{kind === 'incomes' ? '¿Vas a cobrar un servicio?' : 'Registro con trazabilidad'}</h2>{kind === 'incomes' ? <><p>Los cobros y anticipos de servicios confirmados se registran desde su cuenta por cobrar.</p><Link className="text-button" to="/cuentas-por-cobrar">Consultar cuentas por cobrar</Link><p>Este formulario registra ingresos independientes.</p></> : <p>{kind === 'payable' ? 'La obligación y sus pagos son operaciones diferentes. Los pagos se registrarán desde la cuenta y cada uno generará un solo gasto.' : 'Para pagar una obligación existente utiliza su cuenta por pagar. Este formulario registra un gasto independiente o directo al servicio.'}</p>}{kind === 'expenses' && <Link className="text-button" to="/cuentas-por-pagar">Consultar cuentas por pagar</Link>}<Notice kind="info">No se convierten monedas. Revisa el importe antes de guardar.</Notice></aside></div></>
}
