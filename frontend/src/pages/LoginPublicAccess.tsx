import { useEffect, useState } from 'react'
import { Icon } from '../components/Icon'
import { api } from '../services/api'

export interface LoginPublicSettings {
  demonstration: { email: string; password: string } | null
  contacts: { label: string; url: string }[]
}

export default function LoginPublicAccess({ busy, onUse }: { busy: boolean; onUse: (email: string, password: string) => void }) {
  const [settings, setSettings] = useState<LoginPublicSettings | null>(null)
  const [copyStatus, setCopyStatus] = useState('')
  useEffect(() => {
    const controller = new AbortController()
    void api.request<LoginPublicSettings>('/public/access', { signal: controller.signal, notifyUnauthorized: false })
      .then((value) => { if (!controller.signal.aborted) setSettings(value) })
      .catch(() => { /* Optional public presentation settings must never block ordinary sign-in. */ })
    return () => controller.abort()
  }, [])
  const demo = settings?.demonstration
  async function copy() {
    if (!demo) return
    try { await navigator.clipboard.writeText(`Correo: ${demo.email}\nContraseña: ${demo.password}`); setCopyStatus('Credenciales copiadas.') }
    catch { setCopyStatus('No fue posible copiar. Puedes seleccionar las credenciales que aparecen aquí.') }
  }
  return <>
    {demo && <section className="academic-demo-access" aria-labelledby="academic-demo-heading">
      <h3 id="academic-demo-heading"><Icon name="shield" />Acceso de demostración</h3>
      <p>Entorno académico con información ficticia. Las operaciones son compartidas con otros visitantes.</p>
      <dl><div><dt>Correo</dt><dd>{demo.email}</dd></div><div><dt>Contraseña de prueba</dt><dd>{demo.password}</dd></div></dl>
      <div className="academic-demo-actions"><button className="button button-secondary button-small" type="button" onClick={() => { void copy() }}>Copiar credenciales</button>
        <button className="button button-primary button-small" type="button" disabled={busy} onClick={() => onUse(demo.email, demo.password)}>Utilizar credenciales de prueba</button></div>
      <p className="field-hint" role="status" aria-live="polite">{copyStatus || 'El acceso utiliza la autenticación y los permisos habituales del sistema.'}</p>
    </section>}
    {!!settings?.contacts.length && <nav className="login-contact-links" aria-label="Contacto oficial de Los Sureños Tours">
      <span>Comunícate con nosotros</span>{settings.contacts.map((contact) => <a key={contact.label} href={contact.url} target="_blank" rel="noopener noreferrer"><Icon name="globe" />{contact.label}<span className="sr-only"> (abre otra pestaña)</span></a>)}
    </nav>}
  </>
}
