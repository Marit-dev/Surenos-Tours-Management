import { useRef, useState } from 'react'
import type { FormEvent } from 'react'
import { Dialog } from '../../components/Dialog'
import { Notice, Spinner } from '../../components/ui'
import { financeApi } from '../../services/finance'
import type { AccountKind, FinancialAccount, FinancialWrite, Movement, MovementKind } from '../../types/finance'
import { AccountAmounts, WriteFeedback } from './FinanceUi'
import { apiCents, centsText, emptyMoney, estimateBalance, financeDefinitions, financeMoney, movementBody, validateMoney } from './model'
import { MoneyFields } from './MoneyFields'
import { useAccount, useFinancialWrite } from './useFinance'

export type FinanceAction = { type: 'settle' | 'voidAccount'; kind: AccountKind; account: FinancialAccount }
  | { type: 'voidMovement'; kind: MovementKind; movement: Movement; account: FinancialAccount | null }
export function FinancialActionDialog({ action, onClose, onSaved, onReload }: { action: FinanceAction; onClose: () => void; onSaved: (response: FinancialWrite) => void; onReload: () => void }) {
  const account = action.account, receivable = action.kind === 'receivables' || action.kind === 'incomes', settle = action.type === 'settle', accountKind = receivable ? 'receivables' : 'payables'
  const [values, setValues] = useState(() => ({ ...emptyMoney(), currency: account?.currency ?? 1 as const })), [reason, setReason] = useState(''), [errors, setErrors] = useState<Record<string, string>>({}), [revision, setRevision] = useState(0)
  const writer = useFinancialWrite(), form = useRef<HTMLFormElement>(null), latest = useAccount(accountKind, account?.id ?? '', revision, writer.conflict && !!account)
  const title = settle ? receivable ? 'Registrar cobro' : 'Registrar pago' : action.type === 'voidAccount' ? 'Anular cuenta' : 'Anular movimiento'
  const history = settle || action.type === 'voidAccount' ? financeDefinitions[accountKind].base + '/' + account!.id : financeDefinitions[action.kind].base
  const estimate = account ? estimateBalance(account, values.amount) : null
  function close() { if (writer.conflict) onReload(); else onClose() }
  async function submit(e: FormEvent) {
    e.preventDefault(); if (writer.conflict) return
    const invalid = settle ? validateMoney(values, receivable ? 'incomes' : 'expenses', account!) : !reason.trim() || reason.trim().length > 500 ? { reason: 'Indica un motivo de hasta 500 caracteres.' } : {}
    setErrors(invalid); if (Object.keys(invalid).length) { queueMicrotask(() => form.current?.querySelector<HTMLElement>('[aria-invalid="true"]')?.focus()); return }
    const response = await writer.run(() => {
      if (action.type === 'voidMovement') return financeApi.voidMovement(action.kind, action.movement.id, { rowVersion: action.movement.rowVersion, reason: reason.trim() })
      if (action.type === 'voidAccount') return financeApi.voidAccount(action.kind, action.account.id, { rowVersion: action.account.rowVersion, reason: reason.trim() })
      const body = { ...movementBody(values, action.account.currency), rowVersion: action.account.rowVersion }
      return receivable ? financeApi.collect(action.account.id, body) : financeApi.pay(action.account.id, { ...body, expenseCategoryId: values.categoryId })
    })
    if (response) onSaved(response)
  }
  return <Dialog title={title} description={settle ? 'Se registrará un único movimiento en la moneda de esta cuenta. El servidor volverá a comprobar el saldo disponible.' : 'El registro se conserva en el historial. Anular un abono modifica el saldo de su cuenta; no se realiza una devolución bancaria automática.'} busy={writer.busy} onClose={close}><div className="service-dialog-summary"><strong>{action.type === 'voidMovement' ? action.movement.description : action.account.counterparty}</strong>{account && <><span>{account.serviceCode || account.description}</span><strong>{account.isVoided ? 'Neto nominal histórico' : 'Saldo pendiente'}: {financeMoney(account.outstandingBalance, account.currency)}</strong></>}</div>{settle && account && <AccountAmounts account={account} receivable={receivable} />}<form ref={form} noValidate className="finance-action-form" onSubmit={(e) => { void submit(e) }}>{settle ? <><MoneyFields values={values} onChange={(value) => { setValues(value); setErrors({}) }} errors={errors} busy={writer.busy || writer.conflict} expense={!receivable} fixedCurrency={account!.currency} /><button type="button" className="text-button" disabled={writer.busy || writer.conflict} onClick={() => { setValues((current) => ({ ...current, amount: centsText(apiCents(account!.outstandingBalance)!) })); setErrors({}) }}>{receivable ? 'Cobrar saldo completo' : 'Pagar saldo completo'}</button><div className="finance-estimate"><span>Saldo estimado después de esta operación</span><strong>{estimate === null ? '—' : financeMoney(estimate, account!.currency)}</strong><small>Orientativo; el resultado oficial procede del servidor.</small></div></> : <div className="field"><label htmlFor="finance-void-reason">Motivo de anulación *</label><textarea id="finance-void-reason" maxLength={500} required value={reason} disabled={writer.busy || writer.conflict} data-initial-focus aria-invalid={!!errors.reason} aria-describedby="finance-void-reason-hint" onChange={(e) => { setReason(e.target.value); setErrors({}) }} /><p id="finance-void-reason-hint" className={errors.reason ? 'field-error' : 'field-hint'}>{errors.reason || 'Hasta 500 caracteres. Evita información sensible innecesaria.'}</p></div>}<WriteFeedback writer={writer} history={history} />{writer.conflict && <Notice kind="info">La operación fue rechazada. Los datos y la versión originales se conservan; no se volverán a enviar automáticamente.{account && <p>{latest.loading ? 'Consultando el saldo actual…' : latest.data ? 'Saldo actual del servidor: ' + financeMoney(latest.data.outstandingBalance, latest.data.currency) : latest.error || 'No se pudo consultar la cuenta.'}</p>}{latest.error && <button className="text-button" type="button" onClick={() => setRevision((n) => n + 1)}>Consultar saldo de nuevo</button>}<button type="button" className="text-button" onClick={onReload}>Cerrar y actualizar la ficha</button><p>Al cerrar se descartan los campos locales. Revisa el historial antes de iniciar otra operación.</p></Notice>}<div className="dialog-actions"><button className="button button-secondary" type="button" disabled={writer.busy} onClick={close} data-initial-focus={settle ? true : undefined}>Volver</button><button type="submit" className={'button ' + (settle ? 'button-primary' : 'button-danger')} disabled={writer.busy || writer.uncertain || writer.conflict}>{writer.busy ? <><Spinner />Procesando…</> : title}</button></div></form></Dialog>
}
