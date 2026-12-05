export type TripType = 1 | 2
export type ServiceCurrency = 1 | 2
export type LegType = 1 | 2
export type OperationalStatus = 1 | 2 | 3 | 4 | 5
export type ServiceAction = 'edit' | 'confirm' | 'cancel' | 'start' | 'complete'
export interface LegInput { legType: LegType; origin: string; destination: string; departureAt: string; arrivalAt: string; driverId: string | null; vehicleId: string | null }
export interface Leg extends LegInput { id: string; driverName: string | null; licensePlate: string | null; status: OperationalStatus }
export interface ServiceInput { customerId: string; tripType: TripType; passengerCount: number; agreedAmount: number; currency: ServiceCurrency; legs: LegInput[]; rowVersion?: string }
export interface TransportService { id: string; code: string; customerId: string; customerName: string; tripType: TripType; passengerCount: number; agreedAmount: number; currency: ServiceCurrency; status: OperationalStatus; legs: Leg[]; accountReceivableId: string | null; rowVersion: string; availableActions: ServiceAction[]; historicalLegs: Leg[] }
export interface ServicePage { items: TransportService[]; page: number; pageSize: number; totalCount: number }
export interface ServiceQuery { page: number; pageSize: number; search: string; status?: OperationalStatus; customerId?: string; tripType?: TripType; currency?: ServiceCurrency; from?: string; to?: string }
export interface AvailabilityQuery { departureAt: string; arrivalAt: string; passengerCount: number; excludeLegId?: string }
export interface Availability { drivers: { id: string; label: string }[]; vehicles: { id: string; licensePlate: string; description: string; capacity: number }[] }
export interface VersionInput { rowVersion: string }
export interface ConfirmInput extends VersionInput { dueDate: string | null }
export interface CancelInput extends VersionInput { reason: string }
