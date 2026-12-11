# LOS SUREÑOS TOURS — sistema de gestión

Aplicación web privada e independiente de la web pública. Incluye dominio/persistencia, autenticación, autorización, usuarios y catálogos administrativos. La Fase 05A añade el backend de servicios de transporte; su interfaz React se incorporará en Fase 05B.

## Requisitos y versiones

- .NET SDK **10.0.400**, fijado en `global.json` (admite parches de la misma banda). .NET 10 es LTS.
- ASP.NET Core, EF Core SQL Server, Identity EF Core y OpenAPI **10.0.15**.
- Node.js **24.19.0**, rama 24 LTS; npm **11.17.0** usado para el lockfile.
- React **19.3.1**, TypeScript **7.0.2**, Vite **8.4.1**, plugin React **6.3.0**.
- Tailwind CSS y plugin oficial Vite **4.3.5**.
- xUnit **2.9.3**, adaptador Visual Studio **4.0.1**, Microsoft.NET.Test.Sdk **18.12.0**.
- SQL Server **2022 (16.x)** para pruebas relacionales. Se verificó la instancia local Express 16.0.1000.6 con autenticación integrada. Las pruebas SQL usan una base temporal nueva y la eliminan; arrancar la API y ejecutar las demás pruebas no requiere una base.

Versiones estables consultadas en npm y NuGet. `frontend/package-lock.json` fija el árbol exacto del frontend; paquetes NuGet con versiones explícitas.

Referencias: [soporte .NET](https://dotnet.microsoft.com/en-us/platform/support/policy/dotnet-core), [Vite](https://vite.dev/guide/), [Tailwind con Vite](https://tailwindcss.com/docs/installation/using-vite), [OpenAPI](https://learn.microsoft.com/en-us/aspnet/core/fundamentals/openapi/overview?view=aspnetcore-10.0).

## Estructura

```text
SurenosTours.sln
backend/
  .env.example
  src/
    SurenosTours.Domain/
    SurenosTours.Application/
    SurenosTours.Infrastructure/
    SurenosTours.Api/
  tests/
    SurenosTours.UnitTests/
    SurenosTours.IntegrationTests/
frontend/
  .env.example
  src/
    assets/ components/ features/ hooks/ layouts/
    pages/ services/ types/ utils/
docs/
database/
```

Domain no tiene dependencias de otras capas. Application referencia Domain; Infrastructure referencia Application; Api referencia Application e Infrastructure y compone los servicios. Sin abstracciones anticipadas. Ver `docs/README.md` y `database/README.md`.

## Backend local

Desde la raíz, en PowerShell:

```powershell
dotnet restore SurenosTours.sln
dotnet run --project backend/src/SurenosTours.Api --launch-profile http
```

- API: `http://localhost:5080`.
- Health: `http://localhost:5080/health`, devuelve `Healthy`; solo liveness, no comprueba SQL Server.
- OpenAPI: `http://localhost:5080/openapi/v1.json`, solo en Development; sin interfaz Swagger añadida.

No se requiere cadena de conexión para arrancar. El contexto valida su configuración cuando se resuelve para usar persistencia. No crea bases ni aplica migraciones.

`backend/.env.example` documenta las variables; ASP.NET Core **no carga .env automáticamente**. Para el futuro acceso local a SQL Server con autenticación integrada de Windows:

```powershell
$env:ConnectionStrings__DefaultConnection = 'Server=localhost;Database=SurenosTours;Integrated Security=True;Encrypt=True;TrustServerCertificate=True'
```

Alternativamente, guardar la configuración fuera del repositorio:

```powershell
dotnet user-secrets set 'ConnectionStrings:DefaultConnection' 'Server=localhost;Database=SurenosTours;Integrated Security=True;Encrypt=True;TrustServerCertificate=True' --project backend/src/SurenosTours.Api
```

`TrustServerCertificate=True` es solo para desarrollo. `ApplicationDbContext` integra Identity. La autenticación usa cookies HttpOnly y CSRF; no hay registro público, JWT ni usuarios sembrados. La base permanente autorizada es SurenosToursManagementDev, configurada mediante User Secrets fuera del repositorio.

Fuera de Development se habilitan HSTS y redirección HTTPS. Certificados, hosts, autorización y despliegue privado se configurarán en su etapa correspondiente.

## Frontend local

En otra terminal:

```powershell
cd frontend
npm ci
Copy-Item .env.example .env.local
npm run dev
```

Vite escucha en `http://localhost:5173` y reenvía `/api` a la API local en el puerto 5080. El frontend incluye acceso, estructura privada, cuenta personal y gestión de usuarios integrada con la API. `VITE_API_BASE_URL=/api` debe ser una ruta relativa del mismo origen. Las variables `VITE_*` son públicas: nunca colocar secretos en ellas. No se habilita CORS. Consultar [frontend/README.md](frontend/README.md) para rutas y validación.

TypeScript configura `strict: true` en aplicación y herramientas. Tailwind CSS 4 usa `@tailwindcss/vite` y `@theme` en `src/index.css`: primary `#056C6B`, secondary `#123F3B`, accent `#FFB000`, turquoise `#007F83`, background `#FAF9F3`, muted `#EAF0E6`.

## Validación

Desde la raíz:

```powershell
dotnet build SurenosTours.sln --no-restore
dotnet test SurenosTours.sln --no-build
npm --prefix frontend run typecheck
npm --prefix frontend run build
npm --prefix frontend run lint
npm --prefix frontend run test
git status --short
```

UnitTests verifica dominio y contratos de seguridad. IntegrationTests incluye regresión API, metadatos EF, políticas y autenticación HTTP real con SQL Server. Sin la variable explícita `SURENOS_TEST_SQLSERVER`, las pruebas SQL se omiten. Las fixtures sustituyen la conexión y crean bases temporales; nunca ejecutan pruebas contra la base de desarrollo permanente. Configuración en [database/README.md](database/README.md).

## Git y entorno

La Fase 02 está integrada en dev. La Fase 03 se revisa en feature/authentication para su integración en dev. `.gitignore` excluye dependencias, compilaciones, resultados de pruebas, variables locales, secretos, certificados y archivos de base. `.env.example` se incluye sin credenciales.

El sandbox de Windows restringió la consulta de workloads en `dotnet --info` y la caché de plantillas del perfil. Se generó la solución usando temporalmente `DOTNET_CLI_HOME` en `.local/dotnet`, ignorado por Git. Ese ajuste no se requiere en una terminal normal. La restauración de paquetes requirió acceso de red fuera del sandbox.

Informe histórico de inicialización: [docs/initialization.md](docs/initialization.md).

## Fase 02: dominio y persistencia

Once entidades de dominio, enumeraciones operativas/monetarias y ApplicationUser en Infrastructure. Las configuraciones Fluent API definen las relaciones, CHECK, índices únicos, decimal(18,2), anulación y rowversion. No hay saldos persistidos ni tablas separadas de cobros/pagos.

En movimientos vinculados a cuentas, el servicio se deriva de la cuenta; TransportServiceId directo solo se usa sin cuenta. No duplicar asociaciones al consultar los ingresos/gastos de un servicio. Confirmación atómica, sobrepagos y cancelaciones coordinadas se implementarán posteriormente en Application.

- [Diccionario de datos](docs/database/data-dictionary.md).
- [Modelo entidad-relación](docs/database/entity-relationship.md).
- [Reglas implementadas y pendientes](docs/database/business-rules.md).
- [Decisiones técnicas y pendientes](docs/database/pending-decisions.md).
- [Informe e inventario de la Fase 02](docs/database/phase-02-report.md).

La migración InitialDomainModel y su script SQL se conservan sin cambios. No se aplica ninguna migración durante el arranque.

## Fase 03: autenticación y usuarios

- [Autenticación, cookies, CSRF y HTTPS](docs/security/authentication.md).
- [Roles, políticas, auditoría y bootstrap seguro](docs/security/authorization.md).
- [Contratos de API e integración React](docs/api/auth-contracts.md).
- [Informe de la Fase 03](docs/authentication/phase-03-report.md).

La migración nueva UniqueUserEmail agrega unicidad al correo normalizado. Ambas migraciones se aplicaron exclusivamente a la base autorizada SurenosToursManagementDev. Los roles Administrator y Administrative están inicializados; no hay administrador creado porque sus credenciales deben suministrarse externamente.

Los comandos explícitos `--initialize-security` y `--bootstrap-admin` están documentados en autorización. El bootstrap no se ejecuta al arrancar HTTP, no contiene contraseñas predeterminadas y no cambia credenciales de administradores existentes. Login/logout y demás mutaciones requieren CSRF. Los cambios de seguridad y el logout invalidan sesiones existentes mediante SecurityStamp comprobado en cada solicitud.


## Fase 04A: frontend administrativo

Acceso, estructura privada, cuenta y gestión de usuarios con búsqueda/estado/paginación en servidor. Se conserva la identidad visual aprobada. [Informe, pruebas y limitaciones](docs/frontend/phase-04a-report.md) y [evidencias sin datos personales](docs/evidence/frontend/README.md).

## Fase 04B: catálogos administrativos del backend

Clientes, conductores y vehículos disponibles mediante API autenticada, con búsqueda/estado/paginación en SQL Server y auditoría atómica. No modifica el frontend ni agrega migraciones. Documentación: [clientes](docs/api/customers-contracts.md), [conductores](docs/api/drivers-contracts.md), [vehículos](docs/api/vehicles-contracts.md) e [informe de fase](docs/administration/phase-04b-report.md).

## Fase 04C: interfaces de catálogos administrativos

Listados, búsqueda global, filtros, paginación, registro, ficha, edición y cambio de estado de clientes, conductores y vehículos para Administrator y Administrative. Conserva el diseño aprobado y utiliza la API existente. [Integración y rutas](docs/frontend/catalogs-integration.md), [informe de pruebas y límites](docs/frontend/phase-04c-report.md) y [capturas reales con datos de prueba](docs/evidence/catalogs/README.md).

## Fase 05A: backend de servicios de transporte

Servicios e itinerarios completos, reservas y disponibilidad, edición/asignación pendiente, confirmación con cuenta por cobrar única, inicio/finalización de trayectos y cancelación conservadora. Mutaciones coordinadas con catálogos mediante bloqueo SQL común y rowversion del servicio. Sin frontend nuevo, cambios de esquema ni migraciones. [Contratos](docs/api/services-contracts.md), [ciclo de vida](docs/transport/service-lifecycle.md), [disponibilidad/concurrencia](docs/transport/availability-and-concurrency.md) e [informe de fase](docs/transport/phase-05a-report.md).

## Fase 05B: interfaces de servicios de transporte

Listado, registro, edición pendiente, disponibilidad por trayecto, confirmación, cancelación y seguimiento de ida/regreso con los contratos existentes. Mantiene la identidad visual aprobada, sin funciones financieras ni cambios de backend/esquema. [Integración](docs/frontend/transport-integration.md), [pruebas y limitaciones](docs/frontend/phase-05b-report.md) y [evidencias](docs/evidence/transport/README.md).

## Fase 06B: interfaces financieras

Ingresos, gastos, cuentas por cobrar y pagar, abonos, anulaciones autorizadas y categorías con los 22 endpoints existentes. Mantiene monedas separadas y saldos oficiales del servidor, sin nuevos paquetes ni cambios de backend. [Integración](docs/frontend/finance-integration.md), [pruebas y limitaciones](docs/frontend/phase-06b-report.md) y [evidencias sintéticas](docs/evidence/finance/README.md).

## Fase 07: dashboard y reportes

El panel principal es ahora un dashboard ejecutivo con indicadores operativos, finanzas separadas en DOP y USD, gráficos y actividad reciente. La sección Reportes reúne servicios, flujo de efectivo, cuentas por cobrar y cuentas por pagar, con filtros, paginación y totales que calcula el servidor. Todo es de solo lectura, con la política `ReadReports`, y no modifica el esquema ni los módulos financieros. Documentación: [dashboard](docs/api/dashboard-contracts.md), [reportes](docs/api/reports-contracts.md), [informe de fase](docs/reporting/phase-07-report.md) y [evidencias](docs/evidence/dashboard-reports/README.md).

## Producción y demostración

Publicación de React y ASP.NET Core en un mismo origen HTTPS, con SQL Server persistente y preparación explícita de una base sintética independiente. [Guía de publicación y recuperación](docs/deployment/README.md), [preparación y guion de demostración](docs/deployment/demonstration.md), [variables de ejemplo](docs/deployment/production.env.example) e [informe de validación y pendientes](docs/deployment/readiness-report.md). El despliegue externo requiere infraestructura y autorización; no se realiza automáticamente.
