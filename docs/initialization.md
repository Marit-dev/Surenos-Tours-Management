# Informe de inicialización técnica

## Compilación .NET

`dotnet build SurenosTours.sln --no-restore`: correcto, 0 advertencias y 0 errores. SDK 10.0.400; paquetes Microsoft 10.0.15. La primera ejecución restringida fue cancelada al iniciar el compilador; se repitió con permisos de ejecución y pasó.

## Pruebas .NET

`dotnet test SurenosTours.sln --no-build`: 3 pruebas de integración aprobadas, 0 fallidas. Health responde sin SQL Server, OpenAPI devuelve JSON válido en Development y no se publica en Production. UnitTests está preparado sin pruebas todavía; el runner informa que no hay pruebas en ese proyecto.

## TypeScript

`npm --prefix frontend run typecheck`: correcto. Strict explícito en aplicación y herramientas. TypeScript 7.0.2.

## Build del frontend

`npm --prefix frontend run build`: correcto con Vite 8.4.1, React 19.3.1 y Tailwind CSS 4.3.5. `npm --prefix frontend run lint`: correcto. Instalación npm: 0 vulnerabilidades reportadas.

## Estado de Git

Repositorio inicialmente vacío, rama main sin commits. Remoto conservado: https://github.com/Marit-dev/Surenos-Tours-Management.git. Todos los archivos del proyecto son nuevos y están sin seguimiento; no hay archivos agregados al índice. No se hicieron commits, pushes ni despliegues.

Se verificó la exclusión de node_modules, bin, obj, dist, .local y variables de entorno locales. Los dos .env.example permanecen visibles para Git. No se modificó la configuración de Git.

## Problemas y límites del entorno

La consulta dotnet --info encontró un permiso denegado al inspeccionar servicios/workloads de Windows. SDK y runtimes pudieron identificarse. La caché de plantillas del perfil estaba restringida; se usó temporalmente DOTNET_CLI_HOME en .local/dotnet, ignorado. NuGet tuvo cortes transitorios y completó la restauración mediante reintentos. La compilación y las pruebas necesitaron ejecución fuera del sandbox. No quedan errores de validación pendientes.

Se detectó sqlcmd, pero no se verificó una instancia SQL Server ni su versión. No se abrió ninguna conexión, no se creó una base y no se generaron migraciones. Identity se preparó únicamente como dependencia, sin implementar autenticación.

## Archivos generados

No había archivos de proyecto existentes que conservar o modificar. Inventario de archivos nuevos (además de este informe):
- `.editorconfig`
- `.gitignore`
- `Directory.Build.props`
- `README.md`
- `SurenosTours.sln`
- `backend/.env.example`
- `backend/src/SurenosTours.Api/Program.cs`
- `backend/src/SurenosTours.Api/Properties/launchSettings.json`
- `backend/src/SurenosTours.Api/SurenosTours.Api.csproj`
- `backend/src/SurenosTours.Api/appsettings.json`
- `backend/src/SurenosTours.Application/README.md`
- `backend/src/SurenosTours.Application/SurenosTours.Application.csproj`
- `backend/src/SurenosTours.Domain/README.md`
- `backend/src/SurenosTours.Domain/SurenosTours.Domain.csproj`
- `backend/src/SurenosTours.Infrastructure/DependencyInjection.cs`
- `backend/src/SurenosTours.Infrastructure/Persistence/SurenosToursDbContext.cs`
- `backend/src/SurenosTours.Infrastructure/SurenosTours.Infrastructure.csproj`
- `backend/tests/SurenosTours.IntegrationTests/ApiStartupTests.cs`
- `backend/tests/SurenosTours.IntegrationTests/SurenosTours.IntegrationTests.csproj`
- `backend/tests/SurenosTours.UnitTests/README.md`
- `backend/tests/SurenosTours.UnitTests/SurenosTours.UnitTests.csproj`
- `database/README.md`
- `docs/README.md`
- `frontend/.env.example`
- `frontend/.gitignore`
- `frontend/.oxlintrc.json`
- `frontend/README.md`
- `frontend/index.html`
- `frontend/package-lock.json`
- `frontend/package.json`
- `frontend/src/App.tsx`
- `frontend/src/assets/.gitkeep`
- `frontend/src/components/.gitkeep`
- `frontend/src/features/.gitkeep`
- `frontend/src/hooks/.gitkeep`
- `frontend/src/index.css`
- `frontend/src/layouts/.gitkeep`
- `frontend/src/main.tsx`
- `frontend/src/pages/.gitkeep`
- `frontend/src/services/.gitkeep`
- `frontend/src/types/.gitkeep`
- `frontend/src/utils/.gitkeep`
- `frontend/tsconfig.app.json`
- `frontend/tsconfig.json`
- `frontend/tsconfig.node.json`
- `frontend/vite.config.ts`
- `global.json`

