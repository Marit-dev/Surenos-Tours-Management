import { describe, expect, it } from 'vitest'
import { catalogPayload, formValues, lastAvailablePage, queryFrom, returnToList, validateCatalog, withFilter, withPage } from './model'
import type { CatalogKind } from '../../types/catalogs'

describe('contratos y validaciones de catálogos', () => {
  it.each<CatalogKind>(['customers', 'drivers', 'vehicles'])('exige los campos del formulario %s y sus longitudes', (kind) => {
    expect(Object.keys(validateCatalog(kind, formValues())).length).toBeGreaterThan(0)
    const person = { ...formValues(), firstName: 'Prueba', lastName: 'Catálogo', phone: '000', licenseNumber: 'TEST' }
    const vehicle = { ...formValues(), licensePlate: 'TEST', description: 'Vehículo de prueba', capacity: '1' }
    const values = kind === 'vehicles' ? vehicle : person
    expect(validateCatalog(kind, values)).toEqual({})
    expect(Object.keys(validateCatalog(kind, { ...values, firstName: 'a'.repeat(101), licensePlate: 'a'.repeat(21) }))).toHaveLength(1)
    if (kind !== 'vehicles') {
      expect(validateCatalog(kind, { ...values, lastName: 'x'.repeat(101), phone: 'x'.repeat(31) })).toHaveProperty('phone')
      if (kind === 'drivers') expect(validateCatalog(kind, { ...values, licenseNumber: 'x'.repeat(51) })).toHaveProperty('licenseNumber')
    } else expect(validateCatalog(kind, { ...values, description: 'x'.repeat(201) })).toHaveProperty('description')
  })
  it('normaliza correo opcional y no inventa campos en los cuerpos de solicitudes', () => {
    const values = { ...formValues(), firstName: ' Prueba ', lastName: ' Catálogo ', phone: ' 000 ', email: '  ' }
    expect(validateCatalog('customers', values)).toEqual({})
    expect(catalogPayload('customers', values)).toEqual({ firstName: 'Prueba', lastName: 'Catálogo', phone: '000', email: null })
    expect(validateCatalog('customers', { ...values, email: 'invalid' })).toHaveProperty('email')
    expect(validateCatalog('customers', { ...values, email: 'x'.repeat(255) })).toHaveProperty('email')
    expect(catalogPayload('drivers', { ...values, licenseNumber: ' TEST ' })).toEqual({ firstName: 'Prueba', lastName: 'Catálogo', phone: '000', licenseNumber: 'TEST' })
    expect(catalogPayload('vehicles', { ...formValues(), licensePlate: ' test-01 ', description: ' Prueba ', capacity: '12' })).toEqual({ licensePlate: 'TEST-01', description: 'Prueba', capacity: 12 })
  })
  it.each(['0', '-1', '1.2', '2147483648', 'NaN', '', '1e2'])('rechaza capacidad inválida %s', (capacity) => {
    expect(validateCatalog('vehicles', { ...formValues(), licensePlate: 'TEST', description: 'Prueba', capacity })).toHaveProperty('capacity')
  })
  it('conserva filtros al paginar y vuelve al inicio cuando cambian', () => {
    const parameters = new URLSearchParams('pagina=3&buscar=prueba&estado=inactive')
    expect(queryFrom(parameters)).toEqual({ page: 3, pageSize: 10, search: 'prueba', status: 'inactive' })
    expect(queryFrom(withFilter(parameters, 'buscar', 'otro')).page).toBe(1)
    expect(queryFrom(withPage(parameters, 2))).toEqual({ page: 2, pageSize: 10, search: 'prueba', status: 'inactive' })
    expect(queryFrom(new URLSearchParams('pagina=-1&estado=unknown')).page).toBe(1)
    expect(lastAvailablePage(0, 10)).toBe(1); expect(lastAvailablePage(11, 10)).toBe(2)
    expect(returnToList('/clientes?buscar=prueba', '/clientes')).toBe('/clientes?buscar=prueba')
    expect(returnToList('https://external.test/clientes', '/clientes')).toBe('/clientes')
  })
})
