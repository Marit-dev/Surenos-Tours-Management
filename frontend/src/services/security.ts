import { api } from './api'
import type { CreateUser, User, UserPage, UserProfile, UserRole } from '../types/security'

export const authApi = {
  current: () => api.request<User>('/auth/me', { notifyUnauthorized: false }),
  login: (email: string, password: string) => api.request<User>('/auth/login', {
    method: 'POST', body: { email, password }, notifyUnauthorized: false,
  }),
  logout: () => api.request<void>('/auth/logout', { method: 'POST' }),
  changePassword: (currentPassword: string, newPassword: string) => api.request<void>('/auth/change-password', {
    method: 'POST', body: { currentPassword, newPassword },
  }),
}

export const usersApi = {
  list: (page: number, signal?: AbortSignal, search = '', status = 'all') => api.request<UserPage>(`/users?page=${page}&pageSize=10&search=${encodeURIComponent(search)}${status === 'all' ? '' : '&isActive=' + (status === 'active')}`, { ...(signal ? { signal } : {}) }),
  get: (id: string, signal?: AbortSignal) => api.request<User>('/users/' + encodeURIComponent(id), { ...(signal ? { signal } : {}) }),
  create: (data: CreateUser) => api.request<User>('/users', { method: 'POST', body: data }),
  update: (id: string, data: UserProfile) => api.request<User>('/users/' + encodeURIComponent(id), { method: 'PUT', body: data }),
  setRole: (id: string, role: UserRole) => api.request<void>(`/users/${encodeURIComponent(id)}/role`, { method: 'PATCH', body: { role } }),
  setStatus: (id: string, isActive: boolean) => api.request<void>(`/users/${encodeURIComponent(id)}/status`, { method: 'PATCH', body: { isActive } }),
  resetPassword: (id: string, newPassword: string) => api.request<void>(`/users/${encodeURIComponent(id)}/reset-password`, { method: 'POST', body: { newPassword } }),
}
