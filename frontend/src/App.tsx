import { Navigate, Route, Routes } from 'react-router'
import { useAuth } from './hooks/useAuth'
import { RequireAdministrator, RequireCatalogAccess, RequireSession, SessionStatus } from './features/auth/SessionGate'
import CatalogListPage from './features/catalogs/CatalogListPage'
import CatalogFormPage from './features/catalogs/CatalogFormPage'
import CatalogDetailPage from './features/catalogs/CatalogDetailPage'
import { catalogDefinitions } from './features/catalogs/model'
import type { CatalogKind } from './types/catalogs'
import AppLayout from './layouts/AppLayout'
import LoginPage from './pages/LoginPage'
import DashboardPage from './features/dashboard/DashboardPage'
import { AccountsReportPage, CashFlowReportPage, ServicesReportPage } from './features/reports/ReportsPages'
import AccountPage from './pages/AccountPage'
import NotFoundPage from './pages/NotFoundPage'
import UsersPage from './features/users/UsersPage'
import UserFormPage from './features/users/UserFormPage'
import UserDetailPage from './features/users/UserDetailPage'
import ServicesPage from './features/transport/ServicesPage'
import ServiceFormPage from './features/transport/ServiceFormPage'
import ServiceDetailPage from './features/transport/ServiceDetailPage'
import { AccountList, MovementList } from './features/finance/FinanceListPage'
import FinanceFormPage from './features/finance/FinanceFormPage'
import { AccountDetailPage, MovementDetailPage } from './features/finance/FinanceDetailPages'
import { CategoryDetailPage, CategoryFormPage, CategoryListPage } from './features/finance/CategoryPages'

export default function App() {
  const auth = useAuth()
  if (auth.status === 'loading' || auth.status === 'error') return <SessionStatus />
  return <Routes>
    <Route path="/iniciar-sesion" element={<LoginPage />} />
    <Route element={<RequireSession />}>
      <Route element={<AppLayout />}>
        <Route index element={<Navigate to="/inicio" replace />} />
        <Route path="/inicio" element={<DashboardPage />} />
        <Route path="/mi-cuenta" element={<AccountPage />} />
        <Route element={<RequireCatalogAccess />}>
          <Route path="/ingresos" element={<MovementList key="incomes" kind="incomes" />} />
          <Route path="/ingresos/nuevo" element={<FinanceFormPage key="income-form" kind="incomes" />} />
          <Route path="/ingresos/:id" element={<MovementDetailPage kind="incomes" />} />
          <Route path="/gastos" element={<MovementList key="expenses" kind="expenses" />} />
          <Route path="/gastos/nuevo" element={<FinanceFormPage key="expense-form" kind="expenses" />} />
          <Route path="/gastos/:id" element={<MovementDetailPage kind="expenses" />} />
          <Route path="/cuentas-por-cobrar" element={<AccountList key="receivables" kind="receivables" />} />
          <Route path="/cuentas-por-cobrar/:id" element={<AccountDetailPage kind="receivables" />} />
          <Route path="/cuentas-por-pagar" element={<AccountList key="payables" kind="payables" />} />
          <Route path="/cuentas-por-pagar/nuevo" element={<FinanceFormPage key="payable-form" kind="payable" />} />
          <Route path="/cuentas-por-pagar/:id" element={<AccountDetailPage kind="payables" />} />
          <Route path="/categorias-gastos" element={<CategoryListPage />} />
          <Route path="/categorias-gastos/nuevo" element={<CategoryFormPage />} />
          <Route path="/categorias-gastos/:id" element={<CategoryDetailPage />} />
          <Route path="/categorias-gastos/:id/editar" element={<CategoryFormPage />} />
          <Route path="/reportes" element={<Navigate to="/reportes/servicios" replace />} />
          <Route path="/reportes/servicios" element={<ServicesReportPage />} />
          <Route path="/reportes/flujo-de-efectivo" element={<CashFlowReportPage />} />
          <Route path="/reportes/cuentas-por-cobrar" element={<AccountsReportPage key="receivables" kind="receivables" />} />
          <Route path="/reportes/cuentas-por-pagar" element={<AccountsReportPage key="payables" kind="payables" />} />
          <Route path="/servicios" element={<ServicesPage />} />
          <Route path="/servicios/nuevo" element={<ServiceFormPage />} />
          <Route path="/servicios/:id" element={<ServiceDetailPage />} />
          <Route path="/servicios/:id/editar" element={<ServiceFormPage />} />
          {(Object.keys(catalogDefinitions) as CatalogKind[]).map((kind) => {
            const base = catalogDefinitions[kind].base
            return <Route key={kind}>
              <Route path={base} element={<CatalogListPage key={kind} kind={kind} />} />
              <Route path={base + '/nuevo'} element={<CatalogFormPage key={kind} kind={kind} />} />
              <Route path={base + '/:id'} element={<CatalogDetailPage key={kind} kind={kind} />} />
              <Route path={base + '/:id/editar'} element={<CatalogFormPage key={kind} kind={kind} />} />
            </Route>
          })}
        </Route>
        <Route element={<RequireAdministrator />}>
          <Route path="/usuarios" element={<UsersPage />} />
          <Route path="/usuarios/nuevo" element={<UserFormPage />} />
          <Route path="/usuarios/:id" element={<UserDetailPage />} />
          <Route path="/usuarios/:id/editar" element={<UserFormPage />} />
        </Route>
        <Route path="*" element={<NotFoundPage />} />
      </Route>
    </Route>
  </Routes>
}
