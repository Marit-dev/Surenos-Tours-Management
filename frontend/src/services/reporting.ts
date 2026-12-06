import { api } from './api'
import type { AccountReport, AccountReportQuery, CashFlowQuery, CashFlowReport, Dashboard, DashboardQuery, ServiceReport, ServiceReportQuery } from '../types/reporting'

export function reportSearch(query: object) {
  const params = new URLSearchParams()
  for (const [key, value] of Object.entries(query)) if (value !== undefined && value !== '' && value !== null) params.set(key, String(value))
  return params.toString()
}
const options = (signal?: AbortSignal) => signal ? { signal } : {}
const path = (base: string, query: object) => { const search = reportSearch(query); return search ? base + '?' + search : base }
export const reportingApi = {
  dashboard: (query: DashboardQuery, signal?: AbortSignal) => api.request<Dashboard>(path('/dashboard/summary', query), options(signal)),
  services: (query: ServiceReportQuery, signal?: AbortSignal) => api.request<ServiceReport>(path('/reports/services', query), options(signal)),
  cashFlow: (query: CashFlowQuery, signal?: AbortSignal) => api.request<CashFlowReport>(path('/reports/cash-flow', query), options(signal)),
  accounts: (kind: 'receivables' | 'payables', query: AccountReportQuery, signal?: AbortSignal) =>
    api.request<AccountReport>(path(kind === 'receivables' ? '/reports/accounts-receivable' : '/reports/accounts-payable', query), options(signal)),
}
