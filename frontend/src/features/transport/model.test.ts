import { afterEach, describe, expect, it, vi } from 'vitest'
import { canCancel, canComplete, canStart, dateBoundary, filterParameters, listQuery, localTime, moneyCents, moneyNumber, resourceIssues, servicePayload, servicesReturn, serviceValues, toInstant, validateService, validCalendarDate } from './model'
import type { TransportService } from '../../types/transport'

export const exampleService: TransportService = { id: 'service-test', code: 'SRV-TEST', customerId: 'customer-test', customerName: 'Cliente de prueba', tripType: 1, passengerCount: 2, agreedAmount: 1250.5, currency: 1, status: 1, rowVersion: 'opaque-version', accountReceivableId: null, availableActions: ['edit', 'confirm', 'cancel'], historicalLegs: [], legs: [{ id: 'leg-test', legType: 1, origin: 'Origen de prueba', destination: 'Destino de prueba', departureAt: '2031-01-01T14:00:00.1234567Z', arrivalAt: '2031-01-01T15:00:00Z', driverId: null, vehicleId: null, driverName: null, licensePlate: null, status: 1 }] }
afterEach(() => vi.unstubAllEnvs())
describe('contratos, formularios y zona de transporte', () => {
  it.each(['UTC', 'Pacific/Honolulu', 'Asia/Tokyo'])('interpreta hora dominicana independientemente de la zona de ejecución %s', (zone) => {
    vi.stubEnv('TZ', zone)
    expect(toInstant('2031-01-01T10:00')).toBe('2031-01-01T14:00:00.000Z')
    expect(localTime('2031-01-01T14:00:00Z')).toBe('2031-01-01T10:00:00')
    expect(dateBoundary('2031-01-01', true)).toBe('2031-01-02T04:00:00.000Z')
  })
  it.each(['2031-02-30T10:00', '2031-01-01T24:00', '', 'invalid', '2031-01-01'])('rechaza fecha local inválida %s', (text) => expect(toInstant(text)).toBeNull())
  it('conserva segundos fraccionarios originales cuando el horario no se modifica y DueDate es calendario', () => {
    const values = serviceValues(exampleService)
    expect(servicePayload(values, exampleService.rowVersion).legs[0]?.departureAt).toBe(exampleService.legs[0]?.departureAt)
    expect(validCalendarDate('2031-01-01')).toBe(true); expect(validCalendarDate('2031-02-30')).toBe(false)
  })
  it.each(['0', '-1', '1.001', '1e3', '1,25', '10000000000000000', '9999999999999999.99'])('evita importe inválido o pérdida silenciosa de precisión %s', (text) => expect(moneyNumber(text)).toBeNull())
  it('valida dinero como texto y construye el número exacto del contrato sin sumar monedas', () => {
    expect(moneyCents('001250.50')).toBe(125050n); expect(moneyNumber('001250.50')).toBe(1250.5)
    expect(moneyNumber('0.01')).toBe(0.01); expect(moneyNumber('999999.99')).toBe(999999.99)
  })
  it('construye ida y vuelta con enums numéricos y excluye regreso, IDs técnicos y labels al cambiar a ida', () => {
    const values = serviceValues(exampleService)
    values.tripType = 2; values.return = { ...values.outbound, original: undefined, departure: '2031-01-01T11:00', arrival: '2031-01-01T12:00' }
    expect(validateService(values)).toEqual({}); expect(servicePayload(values).legs.map((leg) => leg.legType)).toEqual([1, 2])
    values.tripType = 1
    const payload = servicePayload(values)
    expect(payload.legs).toHaveLength(1); expect(payload.legs[0]).not.toHaveProperty('id'); expect(payload).not.toHaveProperty('code'); expect(payload).not.toHaveProperty('rowVersion')
  })
  it('valida obligatorios, longitudes, pasajeros y orden de regreso', () => {
    expect(validateService(serviceValues())).toHaveProperty('customerId')
    const values = serviceValues(exampleService)
    values.outbound.arrival = values.outbound.departure
    values.outbound.origin = 'x'.repeat(201); values.passengers = '1.2'
    expect(validateService(values)).toHaveProperty('outbound.arrival'); expect(validateService(values)).toHaveProperty('outbound.origin'); expect(validateService(values)).toHaveProperty('passengers')
    values.tripType = 2; values.return = { ...values.outbound, departure: '2031-01-01T09:00' }
    expect(validateService(values)).toHaveProperty('return.departure')
  })
  it('filtra y pagina en servidor con límites dominicanos inclusivos y retorno seguro', () => {
    const parameters = new URLSearchParams('pagina=2&buscar=prueba&estado=2&tipo=2&moneda=2&cliente=c1&desde=2031-01-01&hasta=2031-01-02')
    expect(listQuery(parameters)).toEqual({ page: 2, pageSize: 10, search: 'prueba', status: 2, tripType: 2, currency: 2, customerId: 'c1', from: '2031-01-01T04:00:00.000Z', to: '2031-01-03T04:00:00.000Z' })
    expect(listQuery(filterParameters(parameters, 'buscar', 'otro')).page).toBe(1)
    expect(servicesReturn('//external.test/servicios')).toBe('/servicios'); expect(servicesReturn('/servicios?pagina=2')).toBe('/servicios?pagina=2')
  })
  it('revalida recursos sin ocultar selecciones incompatibles', () => {
    const leg = { ...serviceValues(exampleService).outbound, driverId: 'd1', vehicleId: 'v1' }
    expect(resourceIssues(leg, { drivers: [], vehicles: [] })).toEqual({ driver: true, vehicle: true })
    expect(resourceIssues(leg, null)).toEqual({ driver: false, vehicle: false })
  })
  it('combina availableActions, estado, rol y orden real de los trayectos', () => {
    const confirmed: TransportService = { ...exampleService, status: 2, availableActions: ['start', 'cancel'], legs: [{ ...exampleService.legs[0]!, status: 2 }, { ...exampleService.legs[0]!, id: 'back', legType: 2, status: 2 }] }
    expect(canCancel(confirmed, false)).toBe(false); expect(canCancel(confirmed, true)).toBe(true)
    expect(canStart(confirmed, confirmed.legs[1]!)).toBe(false); expect(canStart(confirmed, confirmed.legs[0]!)).toBe(true)
    confirmed.legs[0]!.status = 4; confirmed.status = 3
    expect(canStart(confirmed, confirmed.legs[1]!)).toBe(true)
    expect(canComplete({ ...confirmed, availableActions: ['complete'] }, { ...confirmed.legs[1]!, status: 3 })).toBe(true)
    expect(canCancel({ ...confirmed, status: 3 }, true)).toBe(false)
  })
})
