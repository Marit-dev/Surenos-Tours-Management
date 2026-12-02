import { createContext } from 'react'
import type { User } from '../../types/security'

export type SessionReason = 'expired' | 'signed-out' | 'password-changed' | 'access-changed'
export interface AuthState {
  user: User | null
  status: 'loading' | 'authenticated' | 'anonymous' | 'error'
  error: string
  reason: SessionReason | null
  refresh: () => Promise<void>
  login: (email: string, password: string) => Promise<void>
  logout: () => Promise<void>
  clearSession: (reason: SessionReason) => void
}
export const AuthContext = createContext<AuthState | null>(null)
