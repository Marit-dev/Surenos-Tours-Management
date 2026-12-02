import { Link } from 'react-router'
import { Icon } from '../components/Icon'

export default function NotFoundPage() {
  return <section className="access-denied card"><Icon name="search" /><p className="eyebrow">Página no encontrada</p><h1>Esta ruta no está disponible</h1><p>Revisa la dirección o regresa al panel principal.</p><Link className="button button-primary" to="/inicio">Volver al panel principal</Link></section>
}
