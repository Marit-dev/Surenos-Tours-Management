import { api } from './api'
import type { AccountKind, AccountQuery, CategoryQuery, CollectionInput, ExpenseCategory, ExpenseInput, FinancePage, FinancialAccount, FinancialWrite, Movement, MovementInput, MovementKind, MovementQuery, PayableInput, PaymentInput, VoidInput } from '../types/finance'

export function financeSearch(query: CategoryQuery | MovementQuery | AccountQuery) {
  const params = new URLSearchParams()
  for (const [key, value] of Object.entries(query)) if (value !== undefined && value !== '') params.set(key, String(value))
  return params.toString()
}
const options = (signal?: AbortSignal) => signal ? { signal } : {}
const idPath = (path: string, id: string) => path + '/' + encodeURIComponent(id)
const accountPath = (kind: AccountKind) => kind === 'receivables' ? '/accounts-receivable' : '/accounts-payable'
export const financeApi = {
  categories: (query: CategoryQuery, signal?: AbortSignal) => api.request<FinancePage<ExpenseCategory>>('/expense-categories?' + financeSearch(query), options(signal)),
  category: (id: string, signal?: AbortSignal) => api.request<ExpenseCategory>(idPath('/expense-categories', id), options(signal)),
  createCategory: (name: string) => api.request<ExpenseCategory>('/expense-categories', { method: 'POST', body: { name } }),
  updateCategory: (id: string, name: string) => api.request<ExpenseCategory>(idPath('/expense-categories', id), { method: 'PUT', body: { name } }),
  categoryStatus: (id: string, isActive: boolean) => api.request<ExpenseCategory>(idPath('/expense-categories', id) + '/status', { method: 'PATCH', body: { isActive } }),
  movements: (kind: MovementKind, query: MovementQuery, signal?: AbortSignal) => api.request<FinancePage<Movement>>('/' + kind + '?' + financeSearch(query), options(signal)),
  movement: (kind: MovementKind, id: string, signal?: AbortSignal) => api.request<Movement>(idPath('/' + kind, id), options(signal)),
  createIncome: (body: MovementInput) => api.request<FinancialWrite>('/incomes', { method: 'POST', body }),
  createExpense: (body: ExpenseInput) => api.request<FinancialWrite>('/expenses', { method: 'POST', body }),
  voidMovement: (kind: MovementKind, id: string, body: VoidInput) => api.request<FinancialWrite>(idPath('/' + kind, id) + '/void', { method: 'POST', body }),
  accounts: (kind: AccountKind, query: AccountQuery, signal?: AbortSignal) => api.request<FinancePage<FinancialAccount>>(accountPath(kind) + '?' + financeSearch(query), options(signal)),
  account: (kind: AccountKind, id: string, signal?: AbortSignal) => api.request<FinancialAccount>(idPath(accountPath(kind), id), options(signal)),
  createPayable: (body: PayableInput) => api.request<FinancialWrite>('/accounts-payable', { method: 'POST', body }),
  collect: (id: string, body: CollectionInput) => api.request<FinancialWrite>(idPath('/accounts-receivable', id) + '/collections', { method: 'POST', body }),
  pay: (id: string, body: PaymentInput) => api.request<FinancialWrite>(idPath('/accounts-payable', id) + '/payments', { method: 'POST', body }),
  voidAccount: (kind: AccountKind, id: string, body: VoidInput) => api.request<FinancialWrite>(idPath(accountPath(kind), id) + '/void', { method: 'POST', body }),
}
