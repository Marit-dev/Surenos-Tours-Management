import { useState } from 'react'
import type { InputHTMLAttributes } from 'react'
import { Icon } from './Icon'

interface FieldProps extends Omit<InputHTMLAttributes<HTMLInputElement>, 'onChange'> {
  label: string
  error?: string
  hint?: string
  onValue: (value: string) => void
}

export function TextField({ label, error, hint, id, onValue, ...props }: FieldProps) {
  return <div className="field"><label htmlFor={id}>{label}</label>
    <input {...props} id={id} onChange={(event) => onValue(event.target.value)} aria-invalid={!!error}
      aria-describedby={[hint ? id + '-hint' : '', error ? id + '-error' : ''].filter(Boolean).join(' ') || undefined} />
    {hint && <p className="field-hint" id={id + '-hint'}>{hint}</p>}
    {error && <p className="field-error" id={id + '-error'}>{error}</p>}
  </div>
}

export function PasswordField({ label, error, hint, id, onValue, ...props }: FieldProps) {
  const [visible, setVisible] = useState(false)
  return <div className="field"><label htmlFor={id}>{label}</label>
    <div className="password-control">
      <input {...props} id={id} type={visible ? 'text' : 'password'} maxLength={128} spellCheck={false} autoCapitalize="none"
        onChange={(event) => onValue(event.target.value)} aria-invalid={!!error}
        aria-describedby={[hint ? id + '-hint' : '', error ? id + '-error' : ''].filter(Boolean).join(' ') || undefined} />
      <button className="password-toggle" type="button" aria-controls={id} aria-pressed={visible}
        aria-label={visible ? 'Ocultar contraseña' : 'Mostrar contraseña'} disabled={props.disabled} onClick={() => setVisible(!visible)}>
        <Icon name={visible ? 'eyeOff' : 'eye'} />
      </button>
    </div>
    {hint && <p className="field-hint" id={id + '-hint'}>{hint}</p>}
    {error && <p className="field-error" id={id + '-error'}>{error}</p>}
  </div>
}
