import type { ReactNode } from 'react'
import { Icon } from './Icon'

export function Spinner({ label = 'Cargando' }: { label?: string }) {
  return <span className="spinner" role="status" aria-label={label} />
}

export function Notice({ children, kind = 'error' }: { children: ReactNode; kind?: 'error' | 'success' | 'info' }) {
  return <div className={'notice notice-' + kind} role={kind === 'error' ? 'alert' : 'status'}>
    <Icon name={kind === 'error' ? 'alert' : kind === 'success' ? 'check' : 'shield'} />
    <div>{children}</div>
  </div>
}

export function PageHeading({ title, description, eyebrow, actions }: {
  title: string; description: string; eyebrow: string; actions?: ReactNode
}) {
  return <div className="page-heading"><div><p className="eyebrow">{eyebrow}</p><h1>{title}</h1><p className="page-description">{description}</p></div>{actions && <div className="heading-actions">{actions}</div>}</div>
}

export function StatusBadge({ active }: { active: boolean }) {
  return <span className={'status-badge ' + (active ? 'status-active' : 'status-inactive')}><span aria-hidden="true" />{active ? 'Activo' : 'Inactivo'}</span>
}

export function LoadingBlock({ label = 'Cargando información…' }: { label?: string }) {
  return <div className="loading-block"><Spinner /><p>{label}</p></div>
}

export function EmptyState({ title, description, children }: { title: string; description: string; children?: ReactNode }) {
  return <div className="empty-state"><div className="empty-icon"><Icon name="users" /></div><h2>{title}</h2><p>{description}</p>{children}</div>
}
