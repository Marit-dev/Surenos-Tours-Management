import { Link } from 'react-router'
import { Icon } from '../../components/Icon'
import { Notice } from '../../components/ui'
import type { FinancialAccount, FinancialStatus, Movement, MovementKind } from '../../types/finance'
import { calendarLabel, financeDefinitions, financeMoney, financialLabels, relatedAccount } from './model'
import type { useFinancialWrite } from './useFinance'

export function FinancialBadge({ status }: { status: FinancialStatus }) { return <span className={'status-badge finance-status-' + status}><span aria-hidden="true" />{financialLabels[status]}</span> }
export function MovementBadge({ voided }: { voided: boolean }) { return <span className={'status-badge ' + (voided ? 'finance-status-4' : 'status-active')}><span aria-hidden="true" />{voided ? 'Anulado' : 'Vigente'}</span> }
export function DueLabel({ account }: { account: FinancialAccount }) { return <span className={account.isOverdue ? 'finance-overdue' : 'field-hint'}>{account.isOverdue && <Icon name="alert" />}{account.isOverdue ? 'Vencida · ' : account.dueDate ? 'Vence: ' : ''}{calendarLabel(account.dueDate)}</span> }
export function AccountProgress({ account, receivable }: { account: FinancialAccount; receivable: boolean }) {
  if (account.isVoided || account.status === 4) return <p className="field-hint">Cuenta anulada · importe histórico no exigible.</p>
  const percent = account.originalAmount > 0 ? Math.min(100, Math.max(0, account.totalPaid / account.originalAmount * 100)) : 0
  return <div className="finance-progress"><progress max={100} value={percent} aria-label={(receivable ? 'Porcentaje cobrado de ' : 'Porcentaje pagado de ') + account.counterparty} /><div><span>{new Intl.NumberFormat('es-DO', { maximumFractionDigits: 1 }).format(percent)}% {receivable ? 'cobrado' : 'pagado'}</span><DueLabel account={account} /></div></div>
}
export function MovementAssociation({ item, kind }: { item: Movement; kind: MovementKind }) {
  return <div className="finance-association">{item.accountId ? <Link to={financeDefinitions[relatedAccount(kind)].base + '/' + item.accountId}>{kind === 'incomes' ? 'Cobro de cuenta' : 'Pago de cuenta'}</Link> : <span>{item.directServiceId ? 'Directo al servicio' : 'Independiente'}</span>}{item.resolvedServiceId && <Link to={'/servicios/' + item.resolvedServiceId}>{item.serviceCode || 'Consultar servicio'}</Link>}</div>
}
export function FinancePagination({ page, max, total, count, busy, onPage, label = 'registros' }: { page: number; max: number; total: number | undefined; count: number; busy: boolean; onPage: (page: number) => void; label?: string }) {
  return <div className="table-footer finance-pagination"><p aria-live="polite">{total === undefined ? 'Consultando resultados…' : `${count} en esta página · ${total} ${label}`}</p><nav className="pagination" aria-label="Paginación"><button className="button button-secondary button-small" type="button" disabled={busy || page <= 1} onClick={() => onPage(page - 1)}>Anterior</button><span>{total === undefined ? 'Consultando…' : `Página ${page} de ${max}`}</span><button className="button button-secondary button-small" type="button" disabled={busy || page >= max} onClick={() => onPage(page + 1)}>Siguiente</button></nav></div>
}
export function ReadError({ message, retry }: { message: string; retry: () => void }) { return <div className="finance-read-error"><Notice>{message}</Notice><button type="button" className="button button-secondary" onClick={retry}>Volver a consultar</button></div> }
export function WriteFeedback({ writer, history }: { writer: ReturnType<typeof useFinancialWrite>; history: string }) {
  return <>{writer.error && <Notice>{writer.error}</Notice>}{writer.uncertain && <Notice kind="info">No se pudo confirmar el resultado. Comprueba el historial o listado antes de registrar otra operación para evitar duplicados. <Link className="text-button" to={history} target="_blank" rel="noreferrer">Consultar registros</Link><button className="text-button" type="button" onClick={writer.acknowledge}>Ya comprobé los registros; permitir otro intento</button></Notice>}</>
}
export function AccountAmounts({ account, receivable }: { account: FinancialAccount; receivable: boolean }) {
  return <dl className="finance-account-amounts"><div><dt>Importe original</dt><dd>{financeMoney(account.originalAmount, account.currency)}</dd></div><div><dt>{receivable ? 'Total cobrado vigente' : 'Total pagado vigente'}</dt><dd>{financeMoney(account.totalPaid, account.currency)}</dd></div><div><dt>Moneda</dt><dd>{account.currency === 1 ? 'Pesos dominicanos · DOP' : 'Dólares estadounidenses · USD'}</dd></div></dl>
}
