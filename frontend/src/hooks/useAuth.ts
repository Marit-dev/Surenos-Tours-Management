import { useContext } from 'react'
import { AuthContext } from '../features/auth/auth-context'

export function useAuth() {
  const context = useContext(AuthContext)
  if (!context) throw new Error('El contexto de sesión no está disponible.')
  return context
}
