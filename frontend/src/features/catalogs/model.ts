import type { CatalogEntry, CatalogInput, CatalogKind, CatalogQuery } from '../../types/catalogs'
import type { IconName } from '../../components/Icon'

export type FieldName = 'firstName' | 'lastName' | 'phone' | 'email' | 'licenseNumber' | 'licensePlate' | 'description' | 'capacity'
export type FormValues = Record<FieldName, string>
export interface CatalogField { name: FieldName; label: string; max?: number; optional?: boolean; type?: 'email' | 'tel' | 'number'; hint?: string }
const person: CatalogField[] = [
  { name: 'firstName', label: 'Nombre', max: 100 }, { name: 'lastName', label: 'Apellido', max: 100 }, { name: 'phone', label: 'Teléfono', type: 'tel', max: 30 },
]
interface CatalogDefinition { title: string; singular: string; create: string; created: string; base: string; icon: IconName; search: string; fields: CatalogField[] }
export const catalogDefinitions: Record<CatalogKind, CatalogDefinition> = {
  customers: { title: 'Clientes', singular: 'cliente', create: 'Nuevo cliente', created: 'El cliente se registró correctamente.', base: '/clientes', icon: 'users', search: 'Nombre, apellido, teléfono o correo', fields: [...person, { name: 'email', label: 'Correo electrónico', type: 'email', max: 254, optional: true, hint: 'Opcional. Puedes dejarlo en blanco.' }] },
  drivers: { title: 'Conductores', singular: 'conductor', create: 'Nuevo conductor', created: 'El conductor se registró correctamente.', base: '/conductores', icon: 'user', search: 'Nombre, apellido, teléfono o licencia', fields: [...person, { name: 'licenseNumber', label: 'Número de licencia', max: 50 }] },
  vehicles: { title: 'Vehículos', singular: 'vehículo', create: 'Nuevo vehículo', created: 'El vehículo se registró correctamente.', base: '/vehiculos', icon: 'vehicle', search: 'Placa o descripción', fields: [{ name: 'licensePlate', label: 'Placa', max: 20, hint: 'Se guardará sin espacios en los extremos y en mayúsculas.' }, { name: 'description', label: 'Descripción', max: 200 }, { name: 'capacity', label: 'Capacidad de pasajeros', type: 'number', hint: 'Cantidad entera mayor que cero.' }] },
}

export function entryValue(entry: CatalogEntry, field: FieldName): string {
  if ('licensePlate' in entry) {
    if (field === 'licensePlate') return entry.licensePlate
    if (field === 'description') return entry.description
    if (field === 'capacity') return String(entry.capacity)
    return ''
  }
  if (field === 'firstName') return entry.firstName
  if (field === 'lastName') return entry.lastName
  if (field === 'phone') return entry.phone
  if (field === 'email' && 'email' in entry) return entry.email ?? ''
  if (field === 'licenseNumber' && 'licenseNumber' in entry) return entry.licenseNumber
  return ''
}
export const entryName = (entry: CatalogEntry) => 'licensePlate' in entry ? entry.licensePlate : `${entry.firstName} ${entry.lastName}`
export function formValues(entry?: CatalogEntry): FormValues {
  const blank: FormValues = { firstName: '', lastName: '', phone: '', email: '', licenseNumber: '', licensePlate: '', description: '', capacity: '' }
  if (entry) for (const name of Object.keys(blank) as FieldName[]) blank[name] = entryValue(entry, name)
  return blank
}
export function validateCatalog(kind: CatalogKind, values: FormValues) {
  const errors: Partial<Record<FieldName, string>> = {}
  for (const field of catalogDefinitions[kind].fields) {
    const value = values[field.name].trim()
    if (!value && !field.optional) errors[field.name] = 'Este campo es obligatorio.'
    else if (field.max && value.length > field.max) errors[field.name] = `Utiliza como máximo ${field.max} caracteres.`
    else if (field.type === 'email' && value && !/^[^\s@]+@[^\s@]+$/.test(value)) errors[field.name] = 'Escribe un correo electrónico válido.'
    else if (field.type === 'number' && (!/^\d+$/.test(value) || !Number.isInteger(Number(value)) || Number(value) < 1 || Number(value) > 2147483647)) errors[field.name] = 'Escribe un número entero entre 1 y 2147483647.'
  }
  return errors
}
export function catalogPayload(kind: CatalogKind, values: FormValues): CatalogInput {
  if (kind === 'vehicles') return { licensePlate: values.licensePlate.trim().toUpperCase(), description: values.description.trim(), capacity: Number(values.capacity) }
  const common = { firstName: values.firstName.trim(), lastName: values.lastName.trim(), phone: values.phone.trim() }
  return kind === 'customers' ? { ...common, email: values.email.trim() || null } : { ...common, licenseNumber: values.licenseNumber.trim() }
}
export function queryFrom(parameters: URLSearchParams): CatalogQuery {
  const value = Number(parameters.get('pagina') || 1)
  const status = parameters.get('estado')
  return { page: Number.isInteger(value) && value >= 1 && value <= 100000 ? value : 1, pageSize: 10, search: parameters.get('buscar') ?? '', status: status === 'active' || status === 'inactive' ? status : 'all' }
}
export function withFilter(parameters: URLSearchParams, name: 'buscar' | 'estado', value: string) {
  const next = new URLSearchParams(parameters); next.set(name, value); next.set('pagina', '1'); return next
}
export function withPage(parameters: URLSearchParams, page: number) {
  const next = new URLSearchParams(parameters); next.set('pagina', String(page)); return next
}
export function lastAvailablePage(total: number, size: number) { return Math.max(1, Math.ceil(total / size)) }
export function returnToList(value: unknown, base: string) {
  if (typeof value !== 'string') return base
  try { const url = new URL(value, 'http://local'); return url.origin === 'http://local' && url.pathname === base ? url.pathname + url.search : base } catch { return base }
}
