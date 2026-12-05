import type { ReactNode } from 'react'
import type { OperationalStatus } from '../../types/transport'
import { Icon } from '../../components/Icon'
import { statusLabels } from './model'

export function OperationalBadge({ status }: { status: OperationalStatus }) { return <span className={'status-badge operational-status-' + status}><span aria-hidden="true" />{statusLabels[status]}</span> }
export function SelectField({ id, label, value, onValue, children, disabled, error }: { id: string; label: string; value: string; onValue: (value: string) => void; children: ReactNode; disabled?: boolean; error?: string }) {
  return <div className="field"><label htmlFor={id}>{label}</label><div className="select-control"><select id={id} value={value} onChange={(event) => onValue(event.target.value)} disabled={disabled} aria-invalid={!!error} aria-describedby={error ? id + '-error' : undefined}>{children}</select><Icon name="down" /></div>{error && <p className="field-error" id={id + '-error'}>{error}</p>}</div>
}
