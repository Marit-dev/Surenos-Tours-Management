export type UserRole = 'Administrator' | 'Administrative'

export interface User {
  id: string
  email: string
  displayName: string
  isActive: boolean
  roles: string[]
}

export interface UserPage {
  items: User[]
  page: number
  pageSize: number
  totalCount: number
}

export interface UserProfile {
  displayName: string
  email: string
}

export interface CreateUser extends UserProfile {
  password: string
  role: UserRole
}

export interface Problem {
  status?: number
  code?: string
  errors?: Record<string, string[]>
}

export const roleLabel = (role: string) =>
  role === 'Administrator' ? 'Administrador' : role === 'Administrative' ? 'Personal administrativo' : 'Sin rol reconocido'

export const userRoleLabel = (user: User) => user.roles.map(roleLabel).join(', ') || 'Sin rol asignado'
