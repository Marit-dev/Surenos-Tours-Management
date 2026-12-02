# LOS SUREÑOS TOURS — sistema de gestión

Aplicación web privada e independiente de la web pública. La Fase 02 incorpora el modelo de dominio, persistencia EF Core/Identity y migración inicial. No incluye casos de uso transaccionales, endpoints CRUD, login ni pantallas funcionales.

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

`TrustServerCertificate=True` es solo para desarrollo. `ApplicationDbContext` integra el modelo Identity y sus siete tablas. Se registran IdentityCore, roles y stores, sin autenticación, endpoints de acceso ni usuarios sembrados.

Fuera de Development se habilitan HSTS y redirección HTTPS. Certificados, hosts, autorización y despliegue privado se configurarán en su etapa correspondiente.

## Frontend local

En otra terminal:

```powershell
cd frontend
npm ci
Copy-Item .env.example .env.local
npm run dev
```

Vite escucha en `http://localhost:5173`. Solo se muestra un marcador estático. `VITE_API_BASE_URL` está preparado sin cliente HTTP ni peticiones todavía. Las variables `VITE_*` son públicas: nunca colocar secretos en ellas. Actualmente no se requiere CORS.

TypeScript configura `strict: true` en aplicación y herramientas. Tailwind CSS 4 usa `@tailwindcss/vite` y `@theme` en `src/index.css`: primary `#056C6B`, secondary `#123F3B`, accent `#FFB000`, turquoise `#007F83`, background `#FAF9F3`, muted `#EAF0E6`.

## Validación

Desde la raíz:

```powershell
dotnet build SurenosTours.sln --no-restore
dotnet test SurenosTours.sln --no-build
npm --prefix frontend run typecheck
npm --prefix frontend run build
npm --prefix frontend run lint
git status --short
```

UnitTests verifica las reglas locales del dominio. IntegrationTests conserva las tres pruebas de API y añade metadatos EF y 11 pruebas SQL Server reales. Sin la variable explícita `SURENOS_TEST_SQLSERVER`, estas 11 se omiten. Configuración, seguridad y comandos en [database/README.md](database/README.md).

## Git y entorno

La inicialización técnica está registrada en main y dev. La Fase 02 se desarrolla en feature/database, sin commits, pushes ni despliegues en esta fase. `.gitignore` excluye dependencias, compilaciones, resultados de pruebas, variables locales, secretos, certificados y archivos de base. `.env.example` se incluye sin credenciales.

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

La migración InitialDomainModel y su script SQL están disponibles para revisión. No se aplica ninguna migración durante el arranque. No se modificaron bases de aplicación ni el frontend.

