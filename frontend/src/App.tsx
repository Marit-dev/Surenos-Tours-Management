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
import HomePage from './pages/HomePage'
import AccountPage from './pages/AccountPage'
import NotFoundPage from './pages/NotFoundPage'
import UsersPage from './features/users/UsersPage'
import UserFormPage from './features/users/UserFormPage'
import UserDetailPage from './features/users/UserDetailPage'
import ServicesPage from './features/transport/ServicesPage'
import ServiceFormPage from './features/transport/ServiceFormPage'
import ServiceDetailPage from './features/transport/ServiceDetailPage'

export default function App() {
  const auth = useAuth()
  if (auth.status === 'loading' || auth.status === 'error') return <SessionStatus />
  return <Routes>
    <Route path="/iniciar-sesion" element={<LoginPage />} />
    <Route element={<RequireSession />}>
      <Route element={<AppLayout />}>
        <Route index element={<Navigate to="/inicio" replace />} />
        <Route path="/inicio" element={<HomePage />} />
        <Route path="/mi-cuenta" element={<AccountPage />} />
        <Route element={<RequireCatalogAccess />}>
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
