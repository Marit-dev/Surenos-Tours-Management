import { TextField } from '../../components/Fields'
import type { ServiceCurrency } from '../../types/transport'
import type { PaymentMethod } from '../../types/finance'
import { currencyLabels } from '../transport/model'
import { SelectField } from '../transport/TransportUi'
import { financeMoney, moneyNumber, paymentLabels } from './model'
import type { MoneyValues } from './model'
import { ReferencePicker } from './ReferencePicker'

export function MoneyFields({ values, onChange, errors, busy, expense = false, obligation = false, fixedCurrency }: { values: MoneyValues; onChange: (value: MoneyValues) => void; errors: Record<string, string>; busy: boolean; expense?: boolean; obligation?: boolean; fixedCurrency?: ServiceCurrency }) {
  function set<K extends keyof MoneyValues>(key: K, value: MoneyValues[K]) { onChange({ ...values, [key]: value }) }
  const amount = moneyNumber(values.amount), currency = fixedCurrency ?? values.currency
  return <>
    <section className="finance-amount-entry"><TextField id="finance-amount" label="Importe *" value={values.amount} inputMode="decimal" maxLength={20} required disabled={busy} onValue={(n) => set('amount', n)} error={errors.amount} hint="Importe positivo, con punto y hasta dos decimales." />{fixedCurrency ? <div className="field"><span className="field-label">Moneda de la cuenta</span><strong>{currencyLabels[fixedCurrency]}</strong><p className="field-hint">Se conserva la moneda de la obligación.</p></div> : <SelectField id="finance-currency" label="Moneda *" value={String(values.currency)} disabled={busy} error={errors.currency} onValue={(n) => set('currency', Number(n) as ServiceCurrency)}>{Object.entries(currencyLabels).map(([key, label]) => <option key={key} value={key}>{label}</option>)}</SelectField>}<div className="finance-amount-preview"><span>Importe de esta operación</span><strong>{amount === null ? '—' : financeMoney(amount, currency)}</strong></div></section>
    {obligation ? <div className="field-grid"><TextField id="finance-creditor" label="Acreedor *" value={values.creditorName} maxLength={200} required disabled={busy} onValue={(n) => set('creditorName', n)} error={errors.creditorName} /><TextField id="finance-due" label="Vencimiento (opcional)" type="date" value={values.dueDate} disabled={busy} onValue={(n) => set('dueDate', n)} error={errors.dueDate} hint="Fecha de calendario, sin conversión de zona." /></div> : <div className="field-grid"><TextField id="finance-occurred" label="Fecha y hora *" type="datetime-local" step={1} value={values.occurredAt} required disabled={busy} onValue={(n) => set('occurredAt', n)} error={errors.occurredAt} hint="Hora de República Dominicana · America/Santo_Domingo." /><SelectField id="finance-method" label="Método de pago *" value={String(values.paymentMethod)} disabled={busy} error={errors.paymentMethod} onValue={(n) => set('paymentMethod', Number(n) as PaymentMethod)}>{Object.entries(paymentLabels).map(([key, label]) => <option key={key} value={key}>{label}</option>)}</SelectField></div>}
    {expense && <ReferencePicker type="category" id="finance-category" value={values.categoryId} label={values.categoryName} required disabled={busy} error={errors.categoryId} onChange={(id, name) => onChange({ ...values, categoryId: id, categoryName: name })} />}
    <TextField id="finance-description" label="Descripción *" value={values.description} maxLength={500} required disabled={busy} onValue={(n) => set('description', n)} error={errors.description} hint="No incluyas información sensible innecesaria." />
  </>
}
