export type CatalogKind = 'customers' | 'drivers' | 'vehicles'
export interface CustomerInput { firstName: string; lastName: string; phone: string; email: string | null }
export interface DriverInput { firstName: string; lastName: string; phone: string; licenseNumber: string }
export interface VehicleInput { licensePlate: string; description: string; capacity: number }
export type CatalogInput = CustomerInput | DriverInput | VehicleInput
interface CatalogIdentity { id: string; isActive: boolean }
export type Customer = CustomerInput & CatalogIdentity
export type Driver = DriverInput & CatalogIdentity
export type Vehicle = VehicleInput & CatalogIdentity
export type CatalogEntry = Customer | Driver | Vehicle
export interface CatalogPage { items: CatalogEntry[]; page: number; pageSize: number; totalCount: number }
export interface CatalogQuery { page: number; pageSize: number; search: string; status: 'all' | 'active' | 'inactive' }
