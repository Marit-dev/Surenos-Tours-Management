import { Navigate, Route, Routes } from 'react-router'
import { useAuth } from './hooks/useAuth'
import { RequireAdministrator, RequireSession, SessionStatus } from './features/auth/SessionGate'
import AppLayout from './layouts/AppLayout'
import LoginPage from './pages/LoginPage'
import HomePage from './pages/HomePage'
import AccountPage from './pages/AccountPage'
import NotFoundPage from './pages/NotFoundPage'
import UsersPage from './features/users/UsersPage'
import UserFormPage from './features/users/UserFormPage'
import UserDetailPage from './features/users/UserDetailPage'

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
