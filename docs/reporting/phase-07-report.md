# Fase 07 — Dashboard y reportes

Implementación del 6 de diciembre de 2026 en `feature/dashboard-reports`, creada desde `origin/dev` en `afcf3e8` (Fase 06B integrada). Se desarrolló en paralelo con la computadora Windows, sin modificar ramas ajenas ni integrar en `dev` o `main`.

**Estado de validación:** el frontend está verificado. El backend está escrito y tiene pruebas, pero **no se ha compilado ni ejecutado**, porque el entorno de desarrollo no tenía acceso a NuGet. Compilación, pruebas backend con SQL Server real, revisión en navegador y capturas quedan **PENDIENTES** y pasan al entorno Windows.

## Alcance

El panel principal (`/inicio`) se reemplazó por un dashboard ejecutivo con cuatro bloques: operación, finanzas, gráficos y actividad. Bajo "Análisis" del menú lateral se agregó una sección de reportes con cuatro pestañas: servicios, flujo de efectivo, cuentas por cobrar y cuentas por pagar. Ambos roles acceden a todo mediante la política `ReadReports`, que ya existía desde la Fase 03.

No se tocaron entidades, configuraciones de EF, migraciones, módulos financieros, auditoría ni seguridad. Tampoco se agregaron dependencias: los gráficos están hechos con SVG y CSS propios.

## Backend

| Capa | Archivo | Contenido |
| --- | --- | --- |
| Application | `Reporting/ReportingContracts.cs` | DTO, consultas y la interfaz `IReportingRepository`. |
| Application | `Reporting/ReportingQueries.cs` | Validación, período dominicano por defecto, conversión a intervalo UTC y granularidad. |
| Infrastructure | `Reporting/ReportingRepository.cs` | Consultas EF con `AsNoTracking`, proyecciones a clases con inicializadores y agregaciones SQL. |
| Api | `Reporting/ReportingEndpoints.cs` | `GET /api/dashboard/summary` y los cuatro `GET /api/reports/*`. |

Cambios mínimos en archivos existentes: el registro del repositorio en `DependencyInjection.cs`, y del caso de uso y los endpoints en `Program.cs`.

Decisiones de implementación:

- La fecha programada de un servicio es la salida de su trayecto de ida. Hay un índice único por servicio y tipo de trayecto, así que unir con la ida da una fila por servicio.
- Los totales de cuentas usan una tabla derivada de cobros o pagos agrupados por cuenta, unida con LEFT JOIN. Con esto `SUM` funciona en SQL Server; un `SUM` sobre una subconsulta correlacionada no está permitido.
- Las series se agrupan en SQL por día dominicano. Los meses se arman en memoria con esas sumas diarias, que son a lo sumo 1096 por moneda.
- El detalle combinado de flujo de efectivo pide a SQL las dos ventanas ya ordenadas y limitadas (ingresos y gastos) y las mezcla. Por eso `page × pageSize` tiene un tope de 10000.
- Los estados financieros se calculan con `FinancialManagement.Status`, la misma función de la Fase 06A.
- El dashboard devuelve ambas monedas en una sola respuesta. El selector DOP/USD solo elige qué bloque mostrar y no hace cálculos en el navegador.

Detalle de contratos: [dashboard](../api/dashboard-contracts.md) y [reportes](../api/reports-contracts.md).

## Frontend

| Ruta | Pantalla |
| --- | --- |
| `/inicio` | Dashboard. Selector de período (este mes, mes anterior, últimos 30 días, últimos 3 meses, este año o personalizado), acceso a registrar servicio, tarjeta destacada de servicios, franja de situación actual, finanzas con DOP/USD, gráfico de ingresos y gastos, barras por estado y por categoría, y actividad reciente con enlaces a las fichas existentes. |
| `/reportes/servicios` | Búsqueda, período, estado y moneda; totales por moneda; tabla paginada. |
| `/reportes/flujo-de-efectivo` | Moneda obligatoria, período, tipo y búsqueda; ingresos − gastos = flujo neto; detalle paginado. |
| `/reportes/cuentas-por-cobrar`, `/reportes/cuentas-por-pagar` | Búsqueda, moneda, estado, vencidas y rango de vencimiento; totales por moneda; tabla paginada. |

Los filtros viven en la URL, así que una vista se puede recargar o compartir tal cual. Los enlaces llevan a rutas que ya existen (`/servicios/:id`, `/ingresos/:id`, `/gastos/:id` y fichas de cuentas). `HomePage.tsx` se eliminó porque el dashboard ocupa su ruta.

El gráfico de líneas usa un par de colores validado con el script de paleta: ingresos `#00968C` y gastos `#B97D00`. Ambos son variantes del turquesa y el ámbar de la marca, ajustadas hasta pasar los controles de croma, separación para daltonismo y contraste 3:1. Tiene leyenda, línea guía con tooltip al pasar el puntero o con las flechas del teclado, y una tabla equivalente desplegable. Las barras muestran siempre su valor.

## Pruebas

Backend (`ReportingTests`, SQL Server real en una base temporal creada y eliminada por la fixture):

- Base vacía: ceros en ambas monedas, series completas y listas vacías.
- Conteo por período con ida y vuelta contada una vez; estados actuales; clientes, conductores y vehículos activos.
- Próximos trayectos sin el regreso retirado ni servicios cancelados.
- Ingresos y gastos por moneda sin movimientos anulados; saldos y vencidos sin cuentas anuladas; un ingreso a las 23:30 del 31 de marzo cae en marzo aunque en UTC ya sea 1 de abril.
- Gastos por categoría, filtro por moneda y granularidad mensual.
- Reportes: totales iguales en cualquier página, filtros, moneda obligatoria en flujo, saldos derivados, filtro de vencidas y estados.
- Validación de período y fechas (400) y acceso sin sesión (401).

Unitarias (4 casos con datos de prueba en línea): período por defecto, intervalo UTC de días dominicanos, rechazo de rangos y granularidad.

Frontend: contratos HTTP de los cinco endpoints, períodos y formatos, dashboard (consulta, cambio de moneda sin recalcular, gráfico por teclado y tabla, período inválido, error con reintento, base vacía) y reportes (totales del backend, paginación, filtros, moneda obligatoria, estados vacío y de error, validación de fechas).

| Verificación | Resultado |
| --- | --- |
| Compilación de la solución .NET | PENDIENTE |
| Unitarias backend (incluidas 4 de Reporting) | PENDIENTE |
| Integración backend con SQL Server real (incluidas 7 de Reporting) | PENDIENTE |
| Regresión backend existente (167 pruebas de la Fase 06) | PENDIENTE |
| Frontend: `npm run typecheck` | Correcto |
| Frontend: `npm run lint` (oxlint) | Correcto, sin advertencias |
| Frontend: `npm run build` | Correcto |
| Frontend: `npm run test` (Vitest) | 153 aprobadas en 16 archivos (137 anteriores y 16 nuevas), 0 fallidas |
| Compatibilidad de contratos | Los 18 records de `ReportingContracts.cs` coinciden campo por campo con `frontend/src/types/reporting.ts`; también coinciden los parámetros de consulta y los valores numéricos de los enums |
| Revisión en navegador con API real | PENDIENTE |
| Capturas reales | PENDIENTE ([instrucciones](../evidence/dashboard-reports/README.md)) |

El frontend se verificó con Node 22; `package.json` declara Node 24, así que npm avisó por la versión del motor, sin otras consecuencias.

### Cómo ejecutar las verificaciones pendientes

Desde la raíz, en PowerShell:

~~~powershell
dotnet restore SurenosTours.sln
dotnet build SurenosTours.sln --no-restore
$env:SURENOS_TEST_SQLSERVER = 'Server=.\SQLEXPRESS;Database=master;Integrated Security=True;Encrypt=True;TrustServerCertificate=True;Connect Timeout=10'
dotnet test SurenosTours.sln --no-build --filter "FullyQualifiedName~Reporting"
dotnet test SurenosTours.sln --no-build
Remove-Item Env:SURENOS_TEST_SQLSERVER
npm --prefix frontend ci
npm --prefix frontend run typecheck; npm --prefix frontend run lint; npm --prefix frontend run build; npm --prefix frontend run test
~~~

Puntos que conviene revisar si falla la traducción de EF:

- `ReportingRepository.DashboardAsync`: agrupación diaria con `OccurredAt.AddHours(offset)` y `.Year/.Month/.Day`.
- `AccountRows`: LEFT JOIN con la tabla derivada de cobros o pagos agrupados (`(decimal?)x.Paid ?? 0m`) y `GroupBy` por moneda sobre esa proyección.
- `ServicesAsync`: `GroupBy` por moneda sobre la proyección `ServiceRow`, que concatena el nombre del cliente.

Estas consultas no cambian el modelo. Si EF no las traduce, se puede reescribir solo la consulta afectada, sin tocar el esquema.

## Limitaciones

- No hay exportación CSV; quedó fuera para priorizar el dashboard y los cuatro reportes.
- El agrupamiento diario asume un desfase fijo, que es el caso de República Dominicana porque no aplica horario de verano.
- El reporte de servicios filtra por cliente mediante la búsqueda por nombre o código. La API también acepta `customerId`, pero la interfaz no tiene selector de cliente.
- Las capturas se tomarán con datos sintéticos en una base temporal creada para ese fin, nunca en una base permanente.

## Archivos afectados

Backend (nuevos): `Application/Reporting/ReportingContracts.cs`, `Application/Reporting/ReportingQueries.cs`, `Infrastructure/Reporting/ReportingRepository.cs`, `Api/Reporting/ReportingEndpoints.cs`, `tests/SurenosTours.IntegrationTests/ReportingTests.cs` y `tests/SurenosTours.UnitTests/ReportingTests.cs`. Backend (modificados): `Api/Program.cs` (4 líneas) e `Infrastructure/DependencyInjection.cs` (1 línea).

Frontend (nuevos): `features/dashboard/DashboardPage.tsx`, `Charts.tsx` y `dashboard.test.tsx`; `features/reports/ReportsPages.tsx`, `model.ts`, `model.test.ts`, `reports.test.tsx` y `usePeriodParams.ts`; `services/reporting.ts` y `reporting.test.ts`; `types/reporting.ts`. Frontend (modificados): `App.tsx`, `layouts/AppLayout.tsx` e `index.css` (estilos añadidos al final). Frontend (eliminado): `pages/HomePage.tsx`.

Documentación y herramientas: `docs/api/dashboard-contracts.md`, `docs/api/reports-contracts.md`, este informe, `docs/evidence/dashboard-reports/README.md`, `database/tools/Phase07Evidence/seed_synthetic_data.py`, y una sección nueva en `README.md` y en `docs/README.md`.

Sin cambios: entidades, configuraciones de EF, migraciones, scripts SQL, módulos y contratos financieros, seguridad, `package.json`, lockfiles y proyectos `.csproj`.

## Estado de Git

Tres commits sobre `afcf3e8` en `feature/dashboard-reports`: backend, frontend y documentación. La rama se publica sin integrar en `dev` ni en `main`.
