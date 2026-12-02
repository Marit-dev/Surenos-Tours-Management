# Informe de Fase 02 — dominio y persistencia

Fecha: 2 de diciembre de 2026. Rama: feature/database, creada desde dev en 7d9b81d66f3bce7a0d41db59635b11e18ce2a24e.

## Entidades implementadas

- Customer: personas particulares, nombres, apellidos, teléfono, correo opcional y estado activo.
- Driver: conductor propio, contacto, licencia y estado activo.
- Vehicle: vehículo propio, placa única, descripción, capacidad positiva y estado activo.
- TransportService: cliente, código único, tipo de viaje, precio total/moneda, pasajeros y estado operativo.
- ServiceLeg: Outbound/Return, origen/destino, salida/llegada, estado y asignaciones opcionales.
- AccountReceivable: única por servicio, importe/moneda copiados del precio y vencimiento opcional.
- AccountPayable: acreedor, descripción, importe/moneda y servicio/vencimiento opcionales.
- IncomeTransaction: ingreso o abono a cuenta por cobrar, método, fecha, moneda e importe.
- ExpenseTransaction: gasto o pago de cuenta por pagar, categoría obligatoria, método, fecha, moneda e importe.
- ExpenseCategory: nombre y desactivación lógica.
- AuditLog: evento explícito, referencia descriptiva al registro, actor e instante.
- ApplicationUser: usuario Identity<Guid>, nombre visible, fecha de creación y estado activo; en Infrastructure.

Domain no depende de Identity, EF Core ni Infrastructure. Se usan nombres técnicos en inglés y documentación en español.

## Relaciones y restricciones

El modelo contiene **18 tablas de entidades y 42 FK**, más __EFMigrationsHistory al aplicar la migración. Las 7 tablas estándar de Identity conservan sus claves, índices y relaciones; todas las FK tienen ON DELETE NO ACTION.

Se implementan relaciones de cliente/servicios, servicio/trayectos, recursos/trayectos, servicio/cuenta por cobrar opcional única, servicio/cuentas por pagar opcionales, cuentas/movimientos, servicios/movimientos directos y categorías/gastos. Usuarios se relacionan con creación, actualización, anulaciones y eventos de auditoría.

Los abonos no duplican la FK del servicio: guardan cuenta y Currency; el servicio se obtiene de la cuenta. Los movimientos sin cuenta admiten servicio directo o independencia total. CHECK impide guardar cuenta y servicio directo a la vez. Esto evita asociaciones contradictorias, incluso para obligaciones sin servicio. Los reportes futuros deben combinar ambos caminos sin duplicación.

Cinco importes decimal(18,2), CHECK > 0, monedas DOP/USD, FK compuestas de cuenta/moneda, código y placa únicos, UNIQUE(TransportServiceId, LegType), validación de pasajeros/capacidad y horarios. El dominio garantiza uno o dos trayectos y compatibilidad con TripType; la base solo impone tipos y máximo de dos por unicidad. La confirmación futura verificará itinerario completo.

Los saldos se calculan desde movimientos no anulados de la cuenta y moneda correctas, sin columnas editables. Requieren el libro completo; no usar lecturas parciales ni asumir protección ante concurrencia de inserciones.

Void conserva movimiento y motivo/instante/responsable. rowversion protege servicio, cuentas y movimientos ante actualizaciones concurrentes del mismo registro. SaveChanges impide borrado físico financiero y edición/borrado de AuditLog; esta barrera no cubre SQL directo. Las limitaciones constan en business-rules.md.

## Migración y script SQL

- Migración EF Core: **20261202112711_InitialDomainModel**.
- Ubicación: backend/src/SurenosTours.Infrastructure/Persistence/Migrations, con Designer y ApplicationDbContextModelSnapshot.
- SQL generado: database/scripts/InitialDomainModel.sql, desde 0 hasta InitialDomainModel.
- Herramienta local: dotnet-ef 10.0.15 en .config/dotnet-tools.json.
- EF confirmó que no hay cambios de modelo pendientes respecto de la migración.
- El script es para revisión, no idempotente, sin USE ni credenciales. No se ejecutó directamente sobre una base de aplicación.
- No se ejecuta migración, EnsureCreated ni conexión SQL al arrancar la API o consultar health.

## Documentación producida

- data-dictionary.md: columnas, descripción, tipos SQL, longitud/precisión, nulabilidad, PK/FK, restricciones, índices y valores SQL predeterminados de todas las tablas.
- entity-relationship.md: Mermaid con todas las FK reales.
- business-rules.md: separación explícita de dominio, SQL, reglas pendientes y límites.
- pending-decisions.md: decisiones técnicas justificadas y validación pendiente con el propietario.
- Este informe, README principal y documentos de arquitectura/persistencia actualizados.

El diccionario y el diagrama se generan desde IDesignTimeModel de ApplicationDbContext mediante database/tools/ModelDocumentation. La utilidad está fuera de la solución principal y no agrega paquetes NuGet. No abre conexión SQL.

## Compilación .NET

dotnet build SurenosTours.sln --no-restore: **correcto, 0 errores y 0 advertencias**.

## Pruebas unitarias

**23 aprobadas**, 0 fallidas, 0 omitidas. Cubren constructores, importes/monedas, itinerarios, fechas, asignaciones locales, abonos/saldos, anulaciones, vínculo canónico y ausencia de dependencias externas en Domain.

## Pruebas de integración y regresión API

**22 aprobadas**, 0 fallidas, 0 omitidas:

- 3 pruebas existentes de health y OpenAPI.
- 8 pruebas de metadatos/configuración/protección EF.
- 11 pruebas contra SQL Server real: migración y snapshot, unicidad de cuenta/trayecto/código/placa, CHECK monetarios y operativos, FK, no cascadas, moneda por cuenta, asociación exclusiva, rowversion, referencias de usuario y asignaciones de trayecto confirmado.

Total de la solución: **45 pruebas aprobadas**. No se utilizó InMemory ni se presentan pruebas de metadatos como evidencia de ejecución SQL.

Sin SURENOS_TEST_SQLSERVER las 11 pruebas SQL se omiten explícitamente. En la validación final se configuró la variable temporalmente y se ejecutaron todas.

## Verificaciones del frontend

TypeScript, build y lint: **correctos**. git diff dev -- frontend: sin cambios. Solo se regeneraron artefactos locales ignorados; ningún archivo fuente ni configuración del frontend se modificó.

## Estado de SQL Server

Instancia identificada antes de las escrituras: **.\\SQLEXPRESS**, servidor MSI-TD-25\\SQLEXPRESS, SQL Server Express 2022 **16.0.1000.6**. Se verificó acceso integrado de Windows y permiso para crear una base aislada.

Las fixtures crearon exclusivamente bases nuevas SurenosTours_Phase02Tests_<GUID>, aplicaron la migración, probaron restricciones reales y eliminaron esas mismas bases. Se confirmó que no quedó ninguna con ese prefijo. La base ficticia de configuración SurenosTours_DesignOnly tampoco fue creada.

**No se aplicaron migraciones ni cambios a bases de aplicación existentes.** La conexión de pruebas fue temporal en el proceso, sin credenciales reales ni cadenas locales persistidas. Configuración segura y pasos para otros equipos en database/README.md.

## Reglas pendientes de Application

- Confirmar servicio, validar itinerario/asignaciones y crear una cuenta por cobrar única de forma atómica e idempotente.
- Evitar sobrepagos mediante aislamiento/bloqueo por cuenta y lectura completa de movimientos; rowversion por registro no protege sumas ni inserciones concurrentes.
- Cancelaciones coordinadas, transiciones de estado, autorización, correcciones y auditoría automática.
- Comparar pasajeros con capacidad, validar conflictos y orden temporal de trayectos.
- Proyectar estado financiero desde saldo, vencimiento y anulación; no se almacena FinancialStatus.
- Consultas financieras por moneda y servicio, contemplando la asociación vía cuenta.

No hay devoluciones automáticas, CRUD, login, interfaces de autenticación, contabilidad avanzada ni gestión especializada de flota. Las decisiones pendientes del propietario están enumeradas en pending-decisions.md.

## Incidencias resueltas y límites

- El sandbox restringe el compilador, acceso a servicios Windows y algunas descargas; se usó ejecución autorizada fuera del sandbox para esas comprobaciones.
- La factory de diseño necesitó los proveedores UserSecrets y EnvironmentVariables; se añadieron ambos de la misma versión 10.0.15.
- Se corrigió una llamada incompatible de inspección de metadatos y una nulabilidad en pruebas antes de la validación final.
- La primera prueba de duplicidad de cuenta fue interceptada por el seguimiento de relaciones 1:1 de EF antes de llegar a SQL. Se limpió el ChangeTracker entre inserciones; ahora la prueba alcanza y valida el índice único real.
- La primera ejecución sin opt-in omitió las 11 pruebas SQL según diseño. Se repitió con conexión explícita y todas pasaron.
- Los controles ORM de historial no impiden SQL directo; no se implementaron triggers ni permisos SQL de producción.
- No queda bloqueo de conexión, compilación o pruebas. No se afirma que los procesos transaccionales pendientes estén implementados.

## Estado de Git

Rama activa feature/database, sin upstream ni publicación. HEAD permanece en el commit base 7d9b81d. main, dev y sus referencias remotas locales no se modificaron. Cambios sin stage; no se realizaron commits, pushes ni despliegues.

No se detectaron secretos mediante revisión y búsqueda de patrones; dependencias, bin/obj, artefactos, archivos de base y configuración local permanecen excluidos. Las advertencias LF/CRLF corresponden a la configuración existente de Git, que no se cambió.

## Inventario de archivos

Listado exacto obtenido del estado final de Git; incluye este informe. Los archivos Designer y Snapshot se generaron con EF, no manualmente.

| Estado | Archivo |
|---|---|
| M | README.md |
| M | backend/src/SurenosTours.Domain/README.md |
| M | backend/src/SurenosTours.Infrastructure/DependencyInjection.cs |
| D | backend/src/SurenosTours.Infrastructure/Persistence/SurenosToursDbContext.cs |
| M | backend/src/SurenosTours.Infrastructure/SurenosTours.Infrastructure.csproj |
| M | backend/tests/SurenosTours.UnitTests/README.md |
| M | database/README.md |
| M | docs/README.md |
| Nuevo | .config/dotnet-tools.json |
| Nuevo | backend/src/SurenosTours.Domain/Common/AuditableEntity.cs |
| Nuevo | backend/src/SurenosTours.Domain/Common/FinancialRecord.cs |
| Nuevo | backend/src/SurenosTours.Domain/Common/Guard.cs |
| Nuevo | backend/src/SurenosTours.Domain/Entities/AccountPayable.cs |
| Nuevo | backend/src/SurenosTours.Domain/Entities/AccountReceivable.cs |
| Nuevo | backend/src/SurenosTours.Domain/Entities/AuditLog.cs |
| Nuevo | backend/src/SurenosTours.Domain/Entities/Customer.cs |
| Nuevo | backend/src/SurenosTours.Domain/Entities/Driver.cs |
| Nuevo | backend/src/SurenosTours.Domain/Entities/ExpenseCategory.cs |
| Nuevo | backend/src/SurenosTours.Domain/Entities/ExpenseTransaction.cs |
| Nuevo | backend/src/SurenosTours.Domain/Entities/IncomeTransaction.cs |
| Nuevo | backend/src/SurenosTours.Domain/Entities/ServiceLeg.cs |
| Nuevo | backend/src/SurenosTours.Domain/Entities/TransportService.cs |
| Nuevo | backend/src/SurenosTours.Domain/Entities/Vehicle.cs |
| Nuevo | backend/src/SurenosTours.Domain/Enums/Currency.cs |
| Nuevo | backend/src/SurenosTours.Domain/Enums/LegType.cs |
| Nuevo | backend/src/SurenosTours.Domain/Enums/PaymentMethod.cs |
| Nuevo | backend/src/SurenosTours.Domain/Enums/ServiceLegStatus.cs |
| Nuevo | backend/src/SurenosTours.Domain/Enums/ServiceStatus.cs |
| Nuevo | backend/src/SurenosTours.Domain/Enums/TripType.cs |
| Nuevo | backend/src/SurenosTours.Infrastructure/Identity/ApplicationUser.cs |
| Nuevo | backend/src/SurenosTours.Infrastructure/Persistence/ApplicationDbContext.cs |
| Nuevo | backend/src/SurenosTours.Infrastructure/Persistence/ApplicationDbContextFactory.cs |
| Nuevo | backend/src/SurenosTours.Infrastructure/Persistence/Configurations/AccountPayableConfiguration.cs |
| Nuevo | backend/src/SurenosTours.Infrastructure/Persistence/Configurations/AccountReceivableConfiguration.cs |
| Nuevo | backend/src/SurenosTours.Infrastructure/Persistence/Configurations/ApplicationUserConfiguration.cs |
| Nuevo | backend/src/SurenosTours.Infrastructure/Persistence/Configurations/AuditLogConfiguration.cs |
| Nuevo | backend/src/SurenosTours.Infrastructure/Persistence/Configurations/ConfigurationHelpers.cs |
| Nuevo | backend/src/SurenosTours.Infrastructure/Persistence/Configurations/CustomerConfiguration.cs |
| Nuevo | backend/src/SurenosTours.Infrastructure/Persistence/Configurations/DriverConfiguration.cs |
| Nuevo | backend/src/SurenosTours.Infrastructure/Persistence/Configurations/ExpenseCategoryConfiguration.cs |
| Nuevo | backend/src/SurenosTours.Infrastructure/Persistence/Configurations/ExpenseTransactionConfiguration.cs |
| Nuevo | backend/src/SurenosTours.Infrastructure/Persistence/Configurations/IncomeTransactionConfiguration.cs |
| Nuevo | backend/src/SurenosTours.Infrastructure/Persistence/Configurations/ServiceLegConfiguration.cs |
| Nuevo | backend/src/SurenosTours.Infrastructure/Persistence/Configurations/TransportServiceConfiguration.cs |
| Nuevo | backend/src/SurenosTours.Infrastructure/Persistence/Configurations/VehicleConfiguration.cs |
| Nuevo | backend/src/SurenosTours.Infrastructure/Persistence/Migrations/20261202112711_InitialDomainModel.Designer.cs |
| Nuevo | backend/src/SurenosTours.Infrastructure/Persistence/Migrations/20261202112711_InitialDomainModel.cs |
| Nuevo | backend/src/SurenosTours.Infrastructure/Persistence/Migrations/ApplicationDbContextModelSnapshot.cs |
| Nuevo | backend/tests/SurenosTours.IntegrationTests/PersistenceModelTests.cs |
| Nuevo | backend/tests/SurenosTours.IntegrationTests/SqlServerDatabaseFixture.cs |
| Nuevo | backend/tests/SurenosTours.IntegrationTests/SqlServerPersistenceTests.cs |
| Nuevo | backend/tests/SurenosTours.UnitTests/DomainModelTests.cs |
| Nuevo | database/scripts/InitialDomainModel.sql |
| Nuevo | database/tools/ModelDocumentation/ModelDocumentation.csproj |
| Nuevo | database/tools/ModelDocumentation/Program.cs |
| Nuevo | docs/database/business-rules.md |
| Nuevo | docs/database/data-dictionary.md |
| Nuevo | docs/database/entity-relationship.md |
| Nuevo | docs/database/pending-decisions.md |
| Nuevo | docs/database/phase-02-report.md |

