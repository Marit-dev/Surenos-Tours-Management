# LOS SUREÑOS TOURS — sistema de gestión

Aplicación web privada e independiente de la web pública. Esta entrega inicializa únicamente la base técnica: sin módulos de negocio, entidades definitivas, migraciones, autenticación ni pantallas funcionales.

## Requisitos y versiones

- .NET SDK **10.0.400**, fijado en `global.json` (admite parches de la misma banda). .NET 10 es LTS.
- ASP.NET Core, EF Core SQL Server, Identity EF Core y OpenAPI **10.0.15**.
- Node.js **24.19.0**, rama 24 LTS; npm **11.17.0** usado para el lockfile.
- React **19.3.1**, TypeScript **7.0.2**, Vite **8.4.1**, plugin React **6.3.0**.
- Tailwind CSS y plugin oficial Vite **4.3.5**.
- xUnit **2.9.3**, adaptador Visual Studio **4.0.1**, Microsoft.NET.Test.Sdk **18.12.0**.
- SQL Server **2022 (16.x)** o instancia compatible para la futura persistencia. No se necesita para arrancar o ejecutar las pruebas actuales. Se detectó `sqlcmd`, pero no se verificó una instancia ni se conectó a una base.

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

`TrustServerCertificate=True` es solo para desarrollo. Identity se incluye como paquete preparatorio, sin registrar autenticación, usuarios, tablas ni endpoints. El modelo se decidirá después.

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

IntegrationTests comprueba health sin SQL Server, OpenAPI válido en Development y su ausencia en Production. UnitTests está preparado y no contiene pruebas: todavía no hay lógica de negocio.

## Git y entorno

Se conserva `main` y el remoto existente, sin commits, pushes ni despliegues. `.gitignore` excluye dependencias, compilaciones, resultados de pruebas, variables locales, secretos, certificados y archivos de base. `.env.example` se incluye sin credenciales.

El sandbox de Windows restringió la consulta de workloads en `dotnet --info` y la caché de plantillas del perfil. Se generó la solución usando temporalmente `DOTNET_CLI_HOME` en `.local/dotnet`, ignorado por Git. Ese ajuste no se requiere en una terminal normal. La restauración de paquetes requirió acceso de red fuera del sandbox.

Resultados e inventario completo: [docs/initialization.md](docs/initialization.md).

