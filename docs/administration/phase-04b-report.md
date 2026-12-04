# Fase 04B — Backend de clientes, conductores y vehículos

Fecha de implementación: 3 de diciembre de 2026. Base: dev, commit `4d807f55597119920f01b21d984c6c7e0b0e418e`. Rama de implementación: `feature/administrative-catalogs`, creada desde dev tras fetch y comprobación de ausencia de divergencias o trabajo previo. La implementación permaneció local hasta la autorización de cierre del 4 de diciembre de 2026.

## Funcionalidades y endpoints

Se reutilizan Customer, Driver y Vehicle. Cada catálogo tiene listado paginado, búsqueda global literal, filtro activo/inactivo, consulta por Guid, creación, actualización completa, desactivación lógica y reactivación. No existe eliminación física ni exposición directa de entidades.

| Recurso | Listar / crear | Consultar / actualizar | Estado lógico |
| --- | --- | --- | --- |
| Clientes | GET / POST /api/customers | GET / PUT /api/customers/{id} | PATCH /api/customers/{id}/status |
| Conductores | GET / POST /api/drivers | GET / PUT /api/drivers/{id} | PATCH /api/drivers/{id}/status |
| Vehículos | GET / POST /api/vehicles | GET / PUT /api/vehicles/{id} | PATCH /api/vehicles/{id}/status |

Quince endpoints. Listados: page, pageSize, search, isActive opcionales, con las convenciones de Fase 04A. Búsqueda por los campos aprobados de cada recurso; filtros aplicados en SQL antes de contar/paginar y orden estable con Id como desempate. Sin filtros se incluyen activos e inactivos. Los listados no materializan todas las filas para filtrarlas en memoria.

Entradas/salidas y ejemplos: [clientes](../api/customers-contracts.md), [conductores](../api/drivers-contracts.md), [vehículos](../api/vehicles-contracts.md) y [convenciones comunes](../api/catalog-conventions.md). OpenAPI expone DTOs, rutas, parámetros, respuestas, cookie y CSRF en Development.

## Arquitectura y decisiones técnicas

- Domain: métodos Update y Activate en las tres entidades. Guard, normalización de placa, metadatos y Deactivate existentes se conservan. Update valida antes de cambiar datos, preservando identidad y creación. Domain permanece sin referencias a EF Core, Identity, ASP.NET o Infrastructure.
- Application: Customer/Driver/VehicleRequest y Response, CatalogQuery, CatalogStatusRequest y CatalogPage. CustomerCatalog, DriverCatalog y VehicleCatalog reutilizan un flujo común de casos de uso para validar, normalizar, crear, consultar, editar y cambiar estado. Se reutilizan SecurityValidation, SecurityResult y SecurityFailure; no se introduce otro sistema de errores.
- Persistencia: una abstracción ICatalogRepository para el flujo común de estos tres recursos. No expone IQueryable ni tipos de EF. CatalogRepository en Infrastructure ejecuta filtros, consultas y escrituras reales en SQL Server.
- Api: composición por DI, handlers concretos tipados para los quince endpoints, ApiResults y CsrfFilter existentes. Se conserva ManageAdministration para Administrator y Administrative. El actor se obtiene de NameIdentifier de la sesión, nunca del cuerpo de la petición.
- Sin nuevas dependencias, bibliotecas, CQRS, mediadores ni repositorios globales para el resto del sistema. SDK comprobado: .NET 10.0.400; se mantienen las versiones existentes.

Los correos opcionales vacíos se normalizan a null; los textos se recortan. Phone no tiene validaciones nuevas ajenas al dominio. Ni correo/teléfono del cliente ni licencia del conductor son únicos. La placa se recorta y convierte a mayúsculas invariantes; no se cambian guiones o espacios interiores. Se reutilizan índice único y CHECK de capacidad positiva existentes. Los errores SQL 2601/2627 de vehículos se devuelven como 409 duplicate_license_plate, sin confiar en una consulta previa vulnerable a carreras.

## Integridad y auditoría

El cambio y AuditLog se guardan en una transacción SQL Serializable. El evento usa EntityType, EntityId, actor autenticado y uno de Customer/Driver/Vehicle + Created/Updated/Activated/Deactivated. Description contiene un resumen genérico, sin datos personales ni payloads. Un error revierte ambas escrituras; la operación rechazada por placa duplicada o uso abierto no deja auditoría parcial. Repetir un estado válido se audita de nuevo.

PUT solo marca modificados los campos editables y UpdatedAt/UpdatedByUserId; no sobrescribe IsActive ni metadatos de creación. PATCH solo cambia estado y actualización. Se recarga el registro antes de responder. No se borra ni se libera ninguna relación histórica.

Política provisional, pendiente de validación del propietario:

1. Cliente: impedir desactivación con TransportService Pending, Confirmed o InProgress. Completed y Cancelled permiten desactivar.
2. Conductor/vehículo: impedir desactivación cuando un ServiceLeg Pending, Confirmed o InProgress lo tenga asignado y su servicio no esté Cancelled.
3. Trayectos Completed/Cancelled y servicios Cancelled no bloquean. Ante servicio Completed con trayecto todavía abierto se bloquea conservadoramente al conductor/vehículo por inconsistencia pendiente de resolver; un servicio completado con trayectos completados permite desactivar.
4. Se permite reactivar. No se modifican estados de servicios/trayectos ni asociaciones desde estos catálogos.

La prueba de integridad recorre siete combinaciones de estados reales y los tres catálogos, comprobando tanto el rechazo/aceptación como la conservación de las FK. [Reglas implementadas y pendientes](../database/business-rules.md).

## Base de datos y entorno de pruebas

Sin cambios de esquema, configuraciones Fluent API, índices, snapshot o migraciones. Las migraciones InitialDomainModel y UniqueUserEmail permanecen intactas; la prueba de persistencia comprueba que no hay migraciones ni cambios de modelo pendientes.

Las pruebas SQL usan la fixture existente: conexión explícita a master mediante SURENOS_TEST_SQLSERVER, nombres temporales aleatorios SurenosTours_Phase02Tests_..., migración de cada base nueva y limpieza verificada por nombre. AuthenticationTestFactory sustituye todas las configuraciones de DbContext. Los administradores y empleados de pruebas tienen contraseñas generadas en memoria mediante valores aleatorios; no se versionan credenciales. No se usa SurenosToursManagementDev, no se modifican datos reales ni se ejecuta bootstrap sobre desarrollo.

El fallo de auditoría se inyecta con un trigger creado y retirado únicamente en la base temporal de esa prueba. Se comprueba que creación y actualización se revierten y no dejan eventos adicionales. No se instalan triggers en bases existentes.

## Verificaciones y resultados

Comandos desde la raíz:

```powershell
dotnet build SurenosTours.sln -c Release --no-restore
# SURENOS_TEST_SQLSERVER debe configurarse externamente apuntando explícitamente a master.
dotnet test SurenosTours.sln -c Release --no-build --logger 'trx;LogFilePrefix=phase04b-final'
npm --prefix frontend run test
git diff --check
git status --short
```

| Comprobación | Resultado final |
| --- | --- |
| Compilación Release | Correcta, 0 errores, 0 advertencias |
| UnitTests | 41 aprobadas, 0 fallidas, 0 omitidas |
| IntegrationTests | 65 aprobadas, 0 fallidas, 0 omitidas; SQL Server real habilitado |
| Backend total | 106 aprobadas: las 88 existentes más 18 nuevas |
| Frontend existente | 13 aprobadas, sin modificar fuentes/configuraciones de frontend |
| Modelo/migraciones | Sin cambios pendientes; migraciones y snapshot intactos |
| Diff y secretos | Sin errores de whitespace ni credenciales literales/archivos locales o compilados entre los cambios |

Las pruebas nuevas abarcan ambos roles, creación/consulta/actualización, validaciones y longitudes, correo opcional, ausencia de unicidades no autorizadas, capacidad, normalización de placa, duplicados en POST/PUT e inserciones concurrentes, búsquedas por cada campo, comodines literales, estado, conteo filtrado y segunda página, inexistentes, estado/reactivación, operaciones abiertas e historial, acceso anónimo, CSRF en cada mutación, auditoría/atomicidad y OpenAPI. El actor se comprueba contra el administrador autenticado. Los DTOs se verifican para no exponer campos adicionales.

Una primera versión genérica de handlers activó una excepción del analizador de rutas ASP.NET (AD0001); se sustituyó por handlers concretos, sin desactivar analizadores. Las compilaciones finales no presentan esa advertencia. No hubo pruebas fallidas ni omitidas en las ejecuciones completas.

## Archivos nuevos y modificados

Nuevos (11):

- backend/src/SurenosTours.Application/Administration/CatalogContracts.cs
- backend/src/SurenosTours.Application/Administration/CatalogServices.cs
- backend/src/SurenosTours.Infrastructure/Administration/CatalogRepository.cs
- backend/src/SurenosTours.Api/Administration/CatalogEndpoints.cs
- backend/tests/SurenosTours.UnitTests/CatalogTests.cs
- backend/tests/SurenosTours.IntegrationTests/CatalogTests.cs
- docs/api/catalog-conventions.md
- docs/api/customers-contracts.md
- docs/api/drivers-contracts.md
- docs/api/vehicles-contracts.md
- docs/administration/phase-04b-report.md

Modificados (7): README.md; backend/src/SurenosTours.Api/Program.cs; backend/src/SurenosTours.Infrastructure/DependencyInjection.cs; las entidades Customer.cs, Driver.cs y Vehicle.cs en backend/src/SurenosTours.Domain/Entities; docs/database/business-rules.md.

## Limitaciones y pendientes

- La política de desactivación requiere validación con el propietario. No hay programación de servicios ni asignaciones nuevas.
- Fase 05 deberá comprobar actividad del cliente/conductor/vehículo dentro de la transacción de asignación y coordinar un protocolo común de bloqueos/versiones con desactivación y cambios de estado, con orden consistente y manejo de interbloqueos/reintentos. Assign ya rechaza objetos inactivos de conductor/vehículo, pero un objeto cargado antes puede estar obsoleto; TransportService no comprueba actividad del cliente por sí solo. No se afirma que esa coordinación futura esté implementada.
- No hay rowversion de catálogos ni control optimista general de sus ediciones: última escritura para datos editables. No se genera migración solo para agregarlo. Count y página usan el mismo filtro, pero no se promete una instantánea común entre peticiones de listado concurrentes.
- No se implementan disponibilidad, horarios, gestión documental, vencimientos, nómina, mantenimiento, combustibles, seguros, GPS ni finanzas.
- Verificación de extremo a extremo por HTTP mediante WebApplicationFactory y SQL Server real; no se implementan pantallas ni pruebas de navegador nuevas en esta fase de backend. El frontend queda para Fase 04C.

## Estado de Git previo al cierre

Rama feature/administrative-catalogs sobre 4d807f5, con 18 archivos locales nuevos/modificados (11/7). Cambios sin staging ni commit; dev, main y referencias remotas sin modificaciones de esta fase. No se realizaron commits, pushes ni despliegues. Las salidas de pruebas, dependencias y compilaciones continúan ignoradas por Git.

## Revisión de cierre — 4 de diciembre de 2026

La autorización de cierre permite registrar y publicar esta implementación e integrarla en dev; no amplía el alcance funcional. Se revisaron el diff completo, los once archivos nuevos y los siete modificados. Tras actualizar referencias, dev y origin/dev coincidían en 4d807f5 y no existía una rama remota previa feature/administrative-catalogs. No se detectaron conflictos o divergencias.

Se confirmó que los quince endpoints conservan ManageAdministration, autenticación y CsrfFilter; el actor se deriva de la sesión y el cambio/auditoría se guardan atómicamente. Se mantienen las reglas provisionales de desactivación, sus límites de concurrencia y los pendientes explícitos de Fase 05. No se modificó código funcional durante el cierre.

La revisión de archivos y patrones de secretos no detectó contraseñas literales, cookies/tokens de sesión, claves privadas, configuraciones locales ni dependencias/artefactos entre los archivos de entrega. Las contraseñas de pruebas continúan generándose aleatoriamente en memoria. Domain sigue independiente de EF Core e Identity.

| Comprobación repetida para el cierre | Resultado |
| --- | --- |
| Build backend Release | Correcto; 0 errores y 0 advertencias |
| UnitTests | 41 aprobadas, 0 fallidas, 0 omitidas |
| IntegrationTests con SQL Server real | 65 aprobadas, 0 fallidas, 0 omitidas |
| Total backend | 106 aprobadas, incluidas todas las pruebas previas |
| TypeScript, lint y build frontend | Correctos |
| Pruebas frontend | 13 aprobadas en 3 archivos |
| EF Core | HasPendingModelChanges false; sin migraciones pendientes en las bases temporales |
| Frontend, esquema, snapshot y migraciones | Sin diferencias respecto de dev de partida |
| git diff --check | Sin errores |

Resultados de esta ejecución: archivos TRX con prefijo phase04b-closure en TestResults, ignorados por Git. Se usa SURENOS_TEST_SQLSERVER con autenticación integrada hacia master; la fixture sustituye DbContext y crea/elimina exclusivamente bases temporales. No se modifica SurenosToursManagementDev ni se ejecutan migraciones sobre datos reales.

### Registro e integración autorizados

Commit de entrega: `feat: implement administrative catalogs backend`. El propio commit que incorpora esta sección contiene el informe y los 18 archivos de la fase. Su hash se obtiene con `git log -1 --format=%H -- docs/administration/phase-04b-report.md` y se entrega también en la respuesta de cierre.

La publicación de feature/administrative-catalogs configura seguimiento con origin. La integración en dev usa exclusivamente avance rápido, verificando de nuevo origin/dev para no sobrescribir trabajo concurrente. Se repiten el build backend, las 106 pruebas con SQL real y las verificaciones frontend sobre dev antes de publicarla. El estado comprobado de las referencias locales/remotas y del árbol se comunica al terminar. No se integra en main, no se utiliza force push, no se eliminan ramas ni se despliega. Las limitaciones funcionales y de Fase 05 descritas arriba se conservan.
