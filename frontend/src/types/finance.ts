import type { ServiceCurrency } from './transport'

export type FinanceCurrency = ServiceCurrency
export type PaymentMethod = 1 | 2 | 3 | 4
export type FinancialStatus = 1 | 2 | 3 | 4
export type MovementKind = 'incomes' | 'expenses'
export type AccountKind = 'receivables' | 'payables'
export interface FinancePage<T> { items: T[]; page: number; pageSize: number; totalCount: number }
export interface ExpenseCategory { id: string; name: string; isActive: boolean }
export interface Movement {
  id: string; amount: number; currency: FinanceCurrency; paymentMethod: PaymentMethod; occurredAt: string; description: string
  directServiceId: string | null; accountId: string | null; resolvedServiceId: string | null; serviceCode: string | null
  expenseCategoryId: string | null; expenseCategoryName: string | null; isVoided: boolean; voidReason: string | null
  voidedAt: string | null; voidedByUserId: string | null; rowVersion: string
}
export interface FinancialAccount {
  id: string; counterparty: string; description: string; transportServiceId: string | null; serviceCode: string | null
  originalAmount: number; currency: FinanceCurrency; totalPaid: number; outstandingBalance: number; status: FinancialStatus
  dueDate: string | null; isOverdue: boolean; isVoided: boolean; voidReason: string | null; voidedAt: string | null
  voidedByUserId: string | null; rowVersion: string
}
export interface FinancialWrite { movement: Movement | null; account: FinancialAccount | null }
export interface MovementInput { amount: number; currency: FinanceCurrency; paymentMethod: PaymentMethod; occurredAt: string; description: string }
export interface ExpenseInput extends MovementInput { expenseCategoryId: string; transportServiceId: string | null }
export interface CollectionInput extends MovementInput { rowVersion: string }
export interface PaymentInput extends CollectionInput { expenseCategoryId: string }
export interface PayableInput { creditorName: string; description: string; amount: number; currency: FinanceCurrency; dueDate: string | null; transportServiceId: string | null }
export interface VoidInput { rowVersion: string; reason: string }
export interface CategoryQuery { page: number; pageSize: number; search?: string; isActive?: boolean }
export interface MovementQuery {
  page: number; pageSize: number; search?: string; from?: string; to?: string; currency?: FinanceCurrency; paymentMethod?: PaymentMethod
  serviceId?: string; isVoided?: boolean; categoryId?: string; accountId?: string
}
export interface AccountQuery { page: number; pageSize: number; search?: string; currency?: FinanceCurrency; status?: FinancialStatus; dueFrom?: string; dueTo?: string; overdue?: boolean; serviceId?: string }
