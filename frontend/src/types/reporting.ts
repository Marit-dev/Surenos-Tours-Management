import type { FinancialStatus, PaymentMethod } from './finance'
import type { LegType, OperationalStatus, ServiceCurrency, TripType } from './transport'

export type MovementType = 1 | 2
export type Granularity = 1 | 2
export interface StatusCount { status: OperationalStatus; count: number }
export interface OperationalSummary { periodServices: number; periodByStatus: StatusCount[]; currentByStatus: StatusCount[]; activeCustomers: number; activeDrivers: number; activeVehicles: number; upcomingLegs: number }
export interface CurrencySummary {
  currency: ServiceCurrency; income: number; expense: number; netCashFlow: number
  receivableOutstanding: number; receivableOverdue: number; overdueReceivables: number
  payableOutstanding: number; payableOverdue: number; overduePayables: number
}
export interface CashFlowPoint { start: string; income: number; expense: number }
export interface CashFlowSeries { currency: ServiceCurrency; points: CashFlowPoint[] }
export interface CategoryTotal { categoryId: string; categoryName: string; currency: ServiceCurrency; amount: number }
export interface UpcomingLeg { serviceId: string; serviceCode: string; legType: LegType; origin: string; destination: string; departureAt: string; status: OperationalStatus }
export interface RecentService { id: string; code: string; customerName: string; tripType: TripType; status: OperationalStatus; scheduledAt: string; agreedAmount: number; currency: ServiceCurrency }
export interface RecentMovement { id: string; type: MovementType; amount: number; currency: ServiceCurrency; occurredAt: string; description: string; serviceId: string | null; serviceCode: string | null; categoryName: string | null; accountId: string | null }
export interface Dashboard {
  from: string; to: string; today: string; granularity: Granularity; generatedAt: string; operations: OperationalSummary
  finance: CurrencySummary[]; cashFlow: CashFlowSeries[]; expensesByCategory: CategoryTotal[]
  upcomingLegs: UpcomingLeg[]; recentServices: RecentService[]; recentMovements: RecentMovement[]
}
export interface DashboardQuery { from?: string; to?: string; currency?: ServiceCurrency }

export interface ServiceReportItem { id: string; code: string; customerId: string; customerName: string; tripType: TripType; scheduledAt: string; status: OperationalStatus; agreedAmount: number; currency: ServiceCurrency }
export interface ServiceReportTotal { currency: ServiceCurrency; count: number; cancelledCount: number; agreedAmount: number }
export interface ServiceReport { items: ServiceReportItem[]; page: number; pageSize: number; totalCount: number; totals: ServiceReportTotal[] }
export interface ServiceReportQuery { page: number; pageSize: number; search?: string; status?: OperationalStatus; customerId?: string; currency?: ServiceCurrency; from?: string; to?: string }

export interface CashFlowItem { id: string; type: MovementType; amount: number; paymentMethod: PaymentMethod; occurredAt: string; description: string; serviceId: string | null; serviceCode: string | null; categoryName: string | null; accountId: string | null }
export interface CashFlowReport { from: string; to: string; currency: ServiceCurrency; income: number; expense: number; netCashFlow: number; incomeCount: number; expenseCount: number; items: CashFlowItem[]; page: number; pageSize: number; totalCount: number }
export interface CashFlowQuery { currency: ServiceCurrency; from?: string; to?: string; page: number; pageSize: number; search?: string; type?: MovementType }

export interface AccountReportItem { id: string; counterparty: string; concept: string; serviceId: string | null; serviceCode: string | null; originalAmount: number; totalPaid: number; outstandingBalance: number; dueDate: string | null; isOverdue: boolean; status: FinancialStatus; currency: ServiceCurrency }
export interface AccountReportTotal { currency: ServiceCurrency; count: number; originalAmount: number; totalPaid: number; outstandingBalance: number; overdueBalance: number }
export interface AccountReport { items: AccountReportItem[]; page: number; pageSize: number; totalCount: number; totals: AccountReportTotal[] }
export interface AccountReportQuery { page: number; pageSize: number; search?: string; currency?: ServiceCurrency; status?: FinancialStatus; overdue?: boolean; dueFrom?: string; dueTo?: string }
