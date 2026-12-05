# Reglas de negocio e integridad

Estado de la Fase 02. Fuente: entidades de Domain, configuraciones de Infrastructure y migración InitialDomainModel. **Definir una columna, enumeración o token no equivale a implementar un proceso transaccional.**

## Estado vigente de Fase 06A

La Fase 06A implementa categorías de gastos, movimientos de ingresos/gastos, obligaciones por pagar, consultas de cuentas por cobrar, cobros/pagos parciales y totales, estados/saldos derivados y anulaciones controladas. No cambia el esquema. Todos los escritores financieros usan el bloqueo compartido SurenosTours.Operations antes de leer saldo, categoría y servicio. Se rechazan sobrepagos, moneda incompatible y registros vinculados a servicios cancelados; auditoría, movimiento y versión de cuenta se confirman juntos.

Los cobros del precio van exclusivamente por la cuenta generada al confirmar; no hay ingresos automáticos. Anticipos antes de confirmar e ingresos adicionales directos quedan pendientes de validación para evitar asociaciones ambiguas. Las reglas históricas conservadas abajo ya no describen carencias implementadas en esta fase. Referencias vigentes: [reglas financieras](../finance/business-rules.md), [contratos](../api/financial-contracts.md) e [informe](../finance/phase-06a-report.md).

## Evolución operativa de Fase 05A

Las tablas y pendientes de Fase 02/04B conservados más abajo son históricos. Fase 03/04A implementó autenticación y usuarios; Fase 04B/04C agregó catálogos; Fase 05A implementa ahora los procesos operativos siguientes sin cambiar el esquema:

| Regla implementada | Protección actual |
| --- | --- |
| Itinerario completo de ida o ida/vuelta | Application y Domain validan cantidad/tipos, lugares, horarios y orden del regreso; UTC explícito |
| Cliente/recursos activos y capacidad | Relectura y validación dentro del bloqueo común; reducción incompatible de capacidad rechazada en catálogos |
| Disponibilidad | Reservas Pending/Confirmed/InProgress de servicio no Cancelled; intervalos semiabiertos, consecutivos admitidos |
| Cambios concurrentes | Serializable + applock SurenosTours.Operations en todas las mutaciones operativas y de catálogos; rowversion del agregado para ediciones/transiciones |
| Código único | SRV- + 26 dígitos hexadecimales aleatorios; índice UNIQUE, sin COUNT/MAX + 1 |
| Confirmación | Servicio/trayectos Confirmed, cuenta única con importe/moneda copiados y auditoría en una transacción; ningún ingreso automático |
| Estados operativos | Start/Complete explícitos; retorno tras ida completada; servicio sigue InProgress entre trayectos y termina al completar todos |
| Cancelación conservadora | Motivo y auditoría; sin cobros, ingresos, gastos u obligaciones vigentes; Confirmed solo Administrator; anulación de cuenta atómica, sin devoluciones |
| Historial | Sin DELETE; Return retirado de un borrador OneWay queda Cancelled en historicalLegs; relaciones financieras conservadas |

La coordinación de asignación/desactivación pendiente en Fase 04B queda implementada para escritores de esta API. No protege SQL externo que ignore el protocolo. Siguen pendientes sobrepagos, cobros/pagos, reembolsos, estados financieros y reportes. Edición/reasignación posterior a confirmar bloqueada provisionalmente. [Ciclo de vida](../transport/service-lifecycle.md), [concurrencia](../transport/availability-and-concurrency.md) y [contratos](../api/services-contracts.md) son las referencias vigentes de esta fase. Las políticas provisionales requieren validación con el propietario.

## Actualización del esquema en Fase 03

La migración independiente 20261202120416_UniqueUserEmail convierte EmailIndex de AspNetUsers.NormalizedEmail en un índice UNIQUE filtrado por IS NOT NULL. Identity normaliza el correo y la API exige correo válido y único. La restricción SQL protege también ante inserciones concurrentes o escrituras que omitan la validación de Identity; permite varios NULL heredados del esquema original, sin permitir login sin correo.

No se alteran InitialDomainModel, las entidades de Domain, las 18 tablas ni las 42 FK. El diccionario y el diagrama reflejan este índice nuevo. Las reglas de autenticación, autorización, revocación de sesiones y protección del último administrador de la Fase 03 se documentan en [autenticación](../security/authentication.md) y [autorización](../security/authorization.md). Las secciones restantes conservan el alcance de negocio de la Fase 02; los casos de uso financieros y operativos siguen pendientes.

## Reglas implementadas

| Regla | Dominio | Persistencia / alcance efectivo |
|---|---|---|
| Clientes particulares | Customer tiene FirstName y LastName; sin entidades jurídicas | Customers sin razón social ni campos fiscales |
| Conductores y vehículos propios | Driver y Vehicle; IsActive y desactivación lógica | Tablas propias, sin gestión especializada de flota |
| Un servicio de ida o ida y vuelta | TripType OneWay/RoundTrip; precio total en TransportService | CHECK de TripType; no se duplica un servicio por retorno |
| Uno o dos trayectos | Constructor crea Outbound. AddLeg rechaza duplicados; OneWay no admite otro; RoundTrip admite Return | UNIQUE(TransportServiceId, LegType) y CHECK de LegType permiten como máximo dos tipos. SQL por sí solo no exige un mínimo ni impide Return en OneWay: la compatibilidad con TripType es de dominio |
| Horarios individuales | Cada ServiceLeg tiene origen, destino y salida/llegada UTC; llegada posterior a salida | CHECK ArrivalAt > DepartureAt; índices por DriverId/VehicleId y rango horario preparan consultas futuras, sin impedir solapamientos |
| Asignaciones pendientes | DriverId y VehicleId opcionales. Assign exige recursos activos y trayecto Pending | FK opcionales. CHECK impide ServiceLeg Confirmed/InProgress/Completed sin ambas asignaciones; no valida el estado del servicio padre |
| Pasajeros y capacidad positivos | Constructores rechazan cero y negativos | CHECK en PassengerCount y Capacity; todavía no se compara capacidad con pasajeros |
| Código y placa únicos | Trim y mayúsculas en constructores | Índices únicos sobre Code y LicensePlate. La comparación de estas columnas usa la collation de la base |
| Importes positivos | Guard.Money rechaza cero, negativos, más de dos decimales y desborde de decimal(18,2) | Cinco columnas monetarias decimal(18,2), con CHECK > 0. SQL Server puede redondear entradas SQL con más de dos decimales; la validación de escala previa está en dominio |
| DOP y USD | Currency validada como enum | varchar(3), collation binaria y CHECK IN ('DOP','USD') en las cinco entidades monetarias |
| Un abono usa moneda de su cuenta | Factories ForAccount toman Currency de la cuenta | FK compuesta (AccountReceivableId, Currency) o (AccountPayableId, Currency) a AK (Id, Currency), sin sumar monedas distintas |
| Una cuenta por cobrar por servicio | AccountReceivable copia servicio, importe y moneda del precio acordado | TransportServiceId obligatorio, FK y UNIQUE; garantiza cero o una cuenta, no su creación automática al confirmar |
| Una cuenta por pagar puede no tener servicio | AccountPayable admite TransportServiceId NULL | FK opcional; CreditorName textual, sin módulo de proveedores |
| Ingresos y gastos independientes | Factories Standalone permiten no asociar cuenta ni servicio | Ambas FK opcionales; categoría de gasto obligatoria |
| Un solo vínculo de servicio por movimiento | ForAccount guarda cuenta y deja TransportServiceId NULL; ResolveTransportServiceId exige la cuenta correcta. Standalone puede guardar servicio directo | CHECK: cuenta NULL OR servicio directo NULL. El servicio de un abono se deriva de la cuenta; **no existen dos referencias de servicio que puedan contradecirse** |
| Cobros y pagos sin tablas duplicadas | IncomeTransaction cobra AccountsReceivable; ExpenseTransaction paga AccountsPayable | No existen tablas Payment/Collection separadas |
| Saldo calculado, sin edición manual | CalculateOutstandingBalance exige movimientos de la cuenta y moneda correctas, rechaza IDs repetidos y excluye movimientos IsVoided | No hay columnas Balance/PaidAmount ni saldos editables; el llamador debe cargar el libro completo y consistente |
| Anticipos y abonos parciales representables | ForAccount admite importes menores al de cuenta; pruebas cubren saldo parcial | Varias transacciones por cuenta. No implementa un flujo de cobro, una confirmación ni una autorización |
| Anulación conservando historial | Void conserva importe y asociación; registra motivo, instante y usuario; rechaza motivo vacío y segunda anulación | CHECK de coherencia de IsVoided/VoidedAt/VoidReason; SaveChanges/SaveChangesAsync rechazan eliminación física de FinancialRecord |
| Concurrencia optimista de registros | RowVersion de servicio, cuentas y movimientos | SQL rowversion y concurrencia EF. Se verificó conflicto real al anular el mismo movimiento desde dos contextos |
| Sin cascadas históricas o financieras | Sin métodos de borrado financiero | Todas las 42 FK usan NO ACTION, incluidas Identity y auditoría |
| Campos de responsabilidad | CreatedAt/By, UpdatedAt/By en registros de dominio; VoidedAt/By y motivo en registros financieros | FK a AspNetUsers, nullable para operaciones del sistema. Cambios mediante métodos del dominio registran UpdatedAt/By; no hay un interceptor que capture modificaciones arbitrarias |
| Auditoría explícita | AuditLog guarda evento, entidad, ID, descripción y actor | SaveChanges rechaza actualización/eliminación de AuditLog. EntityType/EntityId son referencia polimórfica sin FK |
| Modelo de usuarios | ApplicationUser en Infrastructure hereda de IdentityUser<Guid> | Siete tablas Identity, AddIdentityCore/roles/stores. No hay login, endpoints, políticas, usuarios iniciales ni roles sembrados |

## Vínculo canónico de movimientos

Un cobro de un servicio se registra una sola vez:

1. AccountsReceivable referencia TransportServices.
2. IncomeTransactions referencia AccountsReceivable y su Currency; su TransportServiceId directo queda NULL.
3. Para consultar los ingresos del servicio, se combinan movimientos directos (sin cuenta) y movimientos cuya cuenta pertenece al servicio. No se debe consultar solamente IncomeTransactions.TransportServiceId.

Los pagos siguen el mismo criterio con AccountsPayable. Una obligación sin servicio genera pagos sin servicio; no puede añadirse un servicio contradictorio al pago. No se confunde NULL con un servicio desconocido ni se necesita una FK compuesta con servicio nullable. La FK compuesta de moneda siempre referencia columnas no nulas de la cuenta.

Una cuenta con movimientos no puede cambiar de moneda sin invalidar su clave alternativa; el dominio no expone métodos para cambiar moneda o servicio de una cuenta existente. Reclasificación, corrección y autorización quedan pendientes. EF no detecta por rowversion de la cuenta la mera inserción de otro movimiento.

## Pendientes de implementación transaccional en Application

| Proceso | Falta implementar | Protección existente que no completa el proceso |
|---|---|---|
| Confirmar servicio | Validar itinerario completo (1 para OneWay, 2 para RoundTrip), asignaciones, disponibilidad y capacidad; transición de estado y creación de una cuenta por cobrar **en la misma transacción**, con reintentos/idempotencia | Status enum, AddLeg, rowversion del servicio e índice único de cuenta. No hay método ni handler de confirmación |
| Evitar sobrepagos | Cargar movimientos vigentes, recalcular saldo y registrar abono atómicamente; elegir aislamiento/bloqueo por cuenta, tocar su versión y resolver conflictos/reintentos | FK de moneda y rowversion por registro. No se bloquean sobrepagos ni inserciones concurrentes de abonos; el cálculo puede devolver saldo negativo |
| Cancelar servicio o cuenta | Definir transiciones, permisos, efectos sobre trayectos/cuentas/anticipos y auditoría atómica | Void anula un registro aislado; no coordina el agregado ni revierte abonos |
| Asignar recursos | Verificar capacidad, vigencia/licencia, horarios entre servicios y orden temporal del retorno; confirmar o reasignar atómicamente | IDs opcionales, recursos activos en Assign, fechas e índices. Los índices no son exclusiones de intervalos |
| Cambiar estados operativos | Máquina de estados y coordinación de ServiceStatus/ServiceLegStatus | Valores permitidos por enums y CHECK; no existe un flujo operativo |
| Estado financiero | Proyección de pendiente/parcial/pagado/vencido/anulado desde importe, movimientos vigentes, DueDate e IsVoided; definir precedencia | No se almacena FinancialStatus. Método calcula saldo, sin generar el estado ni una pantalla |
| Auditoría automática | Generar AuditLog junto con cada operación, resolver actor autenticado y filtrar información sensible | Entidad y FK listas; los logs se crean explícitamente. No hay captura automática |
| Informes monetarios | Agrupar por moneda; acordar tipos de cambio si se necesitan conversiones | No hay servicio de conversión, suma global multimoneda ni tipos de cambio |
| Autenticación/autorización | Flujos Identity, creación segura de propietario/administrativos, roles y permisos | Solo modelo y stores; sin AddAuthentication, cookies, JWT, login o interfaces |

## Límites explícitos

- Los cálculos de saldo requieren el conjunto **completo** de movimientos de la cuenta. No usar colecciones parciales, paginadas o lecturas concurrentes sin estrategia transaccional. Anular una cuenta no equivale a saldo cero; la condición de anulación debe evaluarse aparte.
- Las protecciones de SaveChanges no interceptan SQL directo, ExecuteDelete/ExecuteUpdate ni herramientas externas. NO ACTION evita borrar registros referenciados, pero no impide por sí solo borrar una transacción aislada. No hay triggers de inmutabilidad ni permisos SQL finos implementados; se deberán restringir los accesos antes de producción.
- No se implementan devoluciones automáticas, conciliación bancaria, asientos contables, facturación fiscal, fiscalidad ni gestión especializada de flota.
- Ningún endpoint CRUD, login ni frontend nuevo forma parte de esta fase.
- Las pruebas de metadatos EF verifican configuración; las pruebas SqlServerPersistenceTests verifican restricciones ejecutadas en SQL Server real. No se utiliza InMemory.

## Fase 04B — Catálogos implementados (3 de diciembre de 2026)

Las tablas anteriores describen el alcance histórico de Fase 02. Autenticación y usuarios ya están implementados en Fase 03/04A. Esta fase agrega únicamente clientes, conductores y vehículos, con política ManageAdministration para Administrator y Administrative, CSRF en escrituras y auditoría transaccional; no agrega flujos de servicios ni finanzas.

| Regla | Implementación actual |
| --- | --- |
| Clientes | CRUD sin eliminación, estado lógico; FirstName/LastName 100, Phone 30, Email opcional 254 con validación. Sin unicidad de contactos |
| Conductores | CRUD sin eliminación, estado lógico; FirstName/LastName 100, Phone 30, LicenseNumber 50. Sin unicidad de licencia |
| Vehículos | Placa recortada y en mayúsculas, obligatoria hasta 20 y única por índice existente; Description 200 y Capacity > 0. Conflictos SQL 2601/2627 traducidos a 409 también bajo inserción concurrente |
| Listados | Búsqueda literal en SQL, estado opcional, paginación acotada y orden determinista; Count tras filtrar |
| Historial | No se eliminan entidades ni relaciones de servicios/trayectos. Cambios y evento de AuditLog atómicos; actor autenticado y descripción sin datos personales |

### Política provisional de desactivación

Pendiente de validación con el propietario:

- Cliente: bloquear si tiene un TransportService Pending, Confirmed o InProgress. Servicios Completed/Cancelled no bloquean al cliente.
- Conductor/vehículo: bloquear si aparece en un ServiceLeg Pending, Confirmed o InProgress de un servicio no Cancelled. Trayectos Completed/Cancelled y servicios Cancelled no bloquean. Un servicio Completed que aún contenga un trayecto abierto se trata conservadoramente como inconsistencia y bloquea ese recurso hasta resolverla.
- La reactivación está permitida. No se libera una asignación ni se modifica un servicio al desactivar un catálogo.
- Comprobación y cambio se realizan dentro de una transacción Serializable, conservando las FK. Esta protección no equivale a un flujo coordinado de asignación aún inexistente.

### Controles pendientes para Fase 05

Antes de crear o reasignar un servicio/trayecto se deberá consultar de nuevo, dentro de la transacción, el estado activo del cliente y de todos los recursos implicados. Assign del dominio ya rechaza objetos de conductor/vehículo inactivos, pero un objeto previamente cargado puede estar obsoleto: esa comprobación por sí sola no coordina procesos concurrentes. El constructor de TransportService tampoco comprueba el estado del cliente.

Se deberá definir un protocolo común entre asignación, transición operativa y desactivación (bloqueos/versiones, orden de adquisición, aislamiento, manejo de interbloqueos y reintentos) y probar carreras entre ambas operaciones. Ningún futuro escritor deberá validar fuera de la transacción y escribir después basándose en ese resultado. También faltan la máquina de estados, consistencia servicio/trayectos, capacidad, disponibilidad y conflictos de horarios. No están implementados por esta fase y no se promete que Serializable en el catálogo, aisladamente, resuelva todas esas carreras.

No hay rowversion de catálogos ni control optimista general de edición; los datos editables usan última escritura. PUT no sobrescribe IsActive ni metadatos de creación. Los conflictos de placa se resuelven en la base. [Informe](../administration/phase-04b-report.md).
