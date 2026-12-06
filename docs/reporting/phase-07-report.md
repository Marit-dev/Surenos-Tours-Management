# Fase 07 — Dashboard y reportes

Implementación del 6 de diciembre de 2026 en `feature/dashboard-reports`, creada desde `origin/dev` en `afcf3e8` (Fase 06B integrada). Se desarrolló en paralelo con la computadora Windows, sin modificar ramas ajenas ni integrar en `dev` o `main`.

**Estado de validación:** entrega original de Claude validada y corregida en Windows, en `feature/phase-07-validation`. Compilación Release correcta, 187 pruebas backend con SQL Server real y 153 frontend aprobadas, cero omitidas. Dashboard y cuatro reportes comprobados con ambos roles, datos sintéticos y diez capturas reales. El detalle de la validación está al final; se conserva la autoría e historial originales.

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
| Compilación de la solución .NET | Release correcta, cero advertencias y errores |
| Unitarias backend | 82 aprobadas; Reporting descubre 11 casos tras ampliar límites extremos |
| Integración backend con SQL Server real | 105 aprobadas; incluye 9 de Reporting |
| Regresión backend existente (167 pruebas de la Fase 06) | Aprobada, incluida en las 187 totales |
| Frontend: `npm run typecheck` | Correcto |
| Frontend: `npm run lint` (oxlint) | Correcto, sin advertencias |
| Frontend: `npm run build` | Correcto |
| Frontend: `npm run test` (Vitest) | 153 aprobadas en 16 archivos (137 anteriores y 16 nuevas), 0 fallidas |
| Compatibilidad de contratos | Los 18 records de `ReportingContracts.cs` coinciden campo por campo con `frontend/src/types/reporting.ts`; también coinciden los parámetros de consulta y los valores numéricos de los enums |
| Revisión en navegador con API real | Correcta: base vacía, Administrator, Administrative, DOP/USD, períodos, filtros, enlaces y móvil |
| Capturas reales | 10 capturas JPEG, solo datos sintéticos ([inventario](../evidence/dashboard-reports/README.md)) |

El frontend se verificó con Node 22; `package.json` declara Node 24, así que npm avisó por la versión del motor, sin otras consecuencias.

### Comandos de verificación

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

Los tres puntos siguientes se ejecutaron correctamente contra SQL Server real, sin reescribir consultas ni trasladar agregados completos a memoria:

- `ReportingRepository.DashboardAsync`: agrupación diaria con `OccurredAt.AddHours(offset)` y `.Year/.Month/.Day`.
- `AccountRows`: LEFT JOIN con la tabla derivada de cobros o pagos agrupados (`(decimal?)x.Paid ?? 0m`) y `GroupBy` por moneda sobre esa proyección.
- `ServicesAsync`: `GroupBy` por moneda sobre la proyección `ServiceRow`, que concatena el nombre del cliente.

Estas consultas no cambian el modelo. Si EF no las traduce, se puede reescribir solo la consulta afectada, sin tocar el esquema.

## Limitaciones

- No hay exportación CSV; quedó fuera para priorizar el dashboard y los cuatro reportes.
- El agrupamiento diario asume un desfase fijo, que es el caso de República Dominicana porque no aplica horario de verano.
- El reporte de servicios filtra por cliente mediante la búsqueda por nombre o código. La API también acepta `customerId`, pero la interfaz no tiene selector de cliente.
- Las capturas se tomaron con datos sintéticos y API real. La base temporal se eliminó al terminar.

## Archivos afectados

Backend (nuevos): `Application/Reporting/ReportingContracts.cs`, `Application/Reporting/ReportingQueries.cs`, `Infrastructure/Reporting/ReportingRepository.cs`, `Api/Reporting/ReportingEndpoints.cs`, `tests/SurenosTours.IntegrationTests/ReportingTests.cs` y `tests/SurenosTours.UnitTests/ReportingTests.cs`. Backend (modificados): `Api/Program.cs` (4 líneas) e `Infrastructure/DependencyInjection.cs` (1 línea).

Frontend (nuevos): `features/dashboard/DashboardPage.tsx`, `Charts.tsx` y `dashboard.test.tsx`; `features/reports/ReportsPages.tsx`, `model.ts`, `model.test.ts`, `reports.test.tsx` y `usePeriodParams.ts`; `services/reporting.ts` y `reporting.test.ts`; `types/reporting.ts`. Frontend (modificados): `App.tsx`, `layouts/AppLayout.tsx` e `index.css` (estilos añadidos al final). Frontend (eliminado): `pages/HomePage.tsx`.

Documentación y herramientas: `docs/api/dashboard-contracts.md`, `docs/api/reports-contracts.md`, este informe, `docs/evidence/dashboard-reports/README.md`, `database/tools/Phase07Evidence/seed_synthetic_data.py`, y una sección nueva en `README.md` y en `docs/README.md`.

Sin cambios: entidades, configuraciones de EF, migraciones, scripts SQL, módulos y contratos financieros, seguridad, `package.json`, lockfiles y proyectos `.csproj`.

## Estado de Git

Tres commits sobre `afcf3e8` en `feature/dashboard-reports`: backend, frontend y documentación. La rama se publica sin integrar en `dev` ni en `main`.

## Validación y cierre en Windows — 6 de diciembre de 2026

### Historial y alcance

Se verificaron mediante fetch el dev limpio `afcf3e802a43665ba31d45cbf1b5e1bc2b55892d` y los commits originales de Claude:

- `9ab1d87a2064d8e1c9a006d969acab69b8e0558a`: backend.
- `59081101c360385b48ea5f3729029d53949ea94c`: frontend.
- `937d4c8743b847d82629c0d86dd6762d905cbe69`: documentación.

Se creó `feature/phase-07-validation` desde dev y se incorporaron por avance rápido los tres commits, sin aplicar parches ni duplicar cambios. La rama original de Claude conserva su referencia e historial. Los 30 archivos originales corresponden a Reporting y su integración; no hay cambios de entidades, modelo EF, esquema, snapshot, migraciones, contratos financieros, políticas de seguridad ni dependencias. Las únicas modificaciones adicionales de producto son las dos correcciones localizadas descritas abajo.

### Correcciones realizadas

1. `ReportingQueries.Period` valida los años de los límites proporcionados antes de `AddMonths`/`AddDays`. Un `from=9999-12-31` sin `to` podía desbordar y producir 500. Ahora se rechaza con 400; se amplían casos unitarios y HTTP, sin cambiar períodos válidos.
2. La franja operativa decía «Pendientes hoy» y «En proceso hoy», aunque cuenta todos los servicios actuales. Se cambió únicamente el texto a «actuales», conservando diseño y consultas.
3. La herramienta de datos sintéticos ya no tiene una URL de desarrollo predeterminada: exige URL loopback con puerto exclusivo y `--database SurenosTours_Phase07Evidence_<GUID>`. Rechaza los puertos habituales 5080/5173 y nombres permanentes; no imprime cuerpos de errores HTTP ni conserva la contraseña tras el login. La guardia no reemplaza la verificación externa de la conexión real de la API. Se verificó además el rechazo del destino permanente antes de cualquier login.

No hubo errores de compilación en la entrega original. Al añadir la prueba de 403 se corrigió una declaración local con dos variables `var` (CS0819) antes de ejecutar la regresión satisfactoria; no se redujeron aserciones ni se omitieron casos. No se modificaron las tres consultas de riesgo identificadas por Claude: todas tradujeron y ejecutaron correctamente en SQL Server.

### SQL Server, contratos y precisión

Las pruebas usan la variable opt-in `SURENOS_TEST_SQLSERVER`, conexión integrada a `master` en SQL Server Express y bases únicas de las fixtures. No utilizan InMemory ni la base permanente. La primera ejecución de Reporting descubrió 9 casos unitarios y 7 de integración, todos aprobados: los cuatro grupos unitarios originales se expanden mediante InlineData, por eso el total inicial real era 183, no 178.

Después de las ampliaciones: **82 unitarias + 105 de integración = 187 aprobadas, cero omitidas y cero fallidas**. Reporting aporta 11 unitarias y 9 de integración. TRX locales ignorados: `phase07-reporting-initial` y `phase07-full`. La prueba de persistencia confirma ausencia de cambios pendientes del modelo EF.

Los casos cubren ida y vuelta una sola vez, cancelados y regresos retirados fuera de próximos trayectos, saldos actuales independientes del período, cuentas/movimientos anulados excluidos, asociaciones canónicas sin duplicación, granularidad diaria/mensual y límites dominicanos. El ingreso USD a las 23:30 del 31 de marzo se agrupa en marzo, no en abril. La prueba adicional de centavos comprueba en SQL ingresos 10.30, gastos 0.10 y flujo 10.20, conservados al cambiar de página.

Los cinco endpoints permiten ambos roles; se verificaron 401 anónimo, 403 para una sesión sintética sin los roles autorizados y 400 por filtros y fechas inválidos. Se conserva `ReadReports`; todos los endpoints nuevos son GET y no crean accesos alternativos. La autorización de escritura financiera permanece intacta.

La carga de evidencias atravesó la API con sesión y CSRF reales. Una comprobación HTTP adicional comparó páginas de un elemento en los cuatro reportes y cotejó cada cuenta con su ficha financiera. Se verificaron JSON camelCase, enumeraciones, fechas, importes, nulls, estructura de páginas, totales y saldos sin depender de la comparación estática C#/TypeScript.

### Navegador, cifras conocidas y evidencias

Se creó exclusivamente `SurenosTours_Phase07Evidence_<GUID>`, aplicando migraciones existentes. Se verificó el dashboard vacío antes de cargar. La API 5086 arrancó con conexión explícita a esa misma base y el frontend 5186 la utilizó mediante proxy; no se reutilizaron los servidores permanentes. Dos cuentas sintéticas con contraseñas aleatorias en memoria fueron suministradas en una página loopback sin logs de valores; el usuario inició sesión manualmente con cada rol.

| Comprobación | Resultado real |
| --- | --- |
| Operación | 10 servicios: 3 completados, 1 en proceso, 3 confirmados, 2 pendientes y 1 cancelado; 7 trayectos futuros |
| Efectivo DOP | Ingresos 20,000; gastos 12,200; flujo neto 7,800 |
| Efectivo USD | Ingresos 380; gastos 160; flujo neto 220 |
| Saldos actuales DOP | Por cobrar 17,500, vencido 10,500; por pagar 21,000, vencido 6,000 |
| Saldos actuales USD | Por cobrar 250; por pagar 200; sin saldo vencido |
| Servicios | Reporte: DOP 8 servicios, importe vigente 55,900 excluyendo el cancelado; USD 2 servicios, importe 630 |
| Filtros de servicios | Búsqueda Ana: dos servicios de ida/vuelta, total 26,500; filtro Completado deja uno por 12,000 |
| Cambio de período | Mes anterior sin movimientos, mantiene saldos actuales; período y situación actual se distinguen |
| Flujo | Moneda USD y solo gastos: 160, ingresos cero y flujo −160; anulados excluidos |
| Cuentas | Filtro de vencidas devuelve las dos por cobrar DOP y total 10,500; fichas Carlos y Taller coinciden en original, pagado y saldo |
| Enlaces y gráficos | Navegación a servicios/cuentas y entre los cuatro reportes; gráfico operable por teclado y tabla equivalente |
| Administrative | Dashboard y cuatro reportes con los mismos totales; sin Usuarios ni anulaciones; ficha conserva operación financiera permitida |
| Móvil | Viewport 390 × 844, ancho útil y scrollWidth 375, sin desbordamiento del documento |

Se generaron **10 capturas reales**, incluidas las ocho prioritarias, base vacía y Administrative. Revisadas: exclusivamente datos sintéticos, sin credenciales, cookies ni datos personales reales. Logo, menú blanco, fondo crema, fuentes y paleta conservados; no se rediseñó el trabajo de Claude. [Inventario y reproducción segura](../evidence/dashboard-reports/README.md).

La comprobación SQL final encontró 10 servicios, 7 cuentas por cobrar, 3 por pagar, 6 ingresos, 10 gastos (uno anulado) y cero cuentas por cobrar duplicadas. Se cerraron las sesiones, detuvieron los cuatro procesos propios y eliminó exclusivamente la base creada con prefijo/GUID validados. Metadata ausente y puertos 5086/5087/5186 sin listeners. No se modificaron datos reales ni credenciales permanentes.

### Frontend y límites restantes

Las **153 pruebas frontend** pasan en Windows con Node 24, también tras la corrección de etiquetas. TypeScript estricto, lint y build de producción correctos. No se añadieron dependencias ni se alteraron archivos de paquetes. Los estados de carga, vacío, error y cancelación de consultas están cubiertos por pruebas y se comprobó base vacía y períodos sin datos en navegador. La paginación entre páginas se contrastó por HTTP real y pruebas SQL/frontend; las diez filas del conjunto visual caben en la primera página de veinte.

Se mantienen las limitaciones de CSV y selector específico de cliente. El desfase fijo UTC−04:00 es coherente con los instantes UTC almacenados y la regla temporal actual de Santo Domingo; no se afirma soporte histórico para otros desfases. El detalle combinado de efectivo mantiene su límite de 10000 registros por ventana. Los indicadores compuestos se leen en varias consultas y no prometen snapshot atómico frente a escrituras concurrentes. La presentación JavaScript conserva las limitaciones numéricas del contrato financiero existente, aunque las sumas del backend permanecen decimales. Las tablas anchas usan desplazamiento interno. Persisten observaciones secundarias del manejador de errores al cancelar lecturas, ya documentadas en Fase 06B, sin ampliar este trabajo a observabilidad.

### Integración autorizada

La entrega validada se publica mediante `feature/phase-07-validation`, conservando los commits originales de Claude. La integración en dev requiere volver a comprobar origin/dev y usar avance rápido, detenerse ante divergencias y repetir compilación, pruebas SQL y controles frontend sobre dev antes de publicarla. El resultado final y el hash se comunican tras verificar las referencias remotas y el árbol limpio. No se modifica main ni la rama original de Claude, no hay force push ni eliminación de ramas y no comienza Fase 08A.

### Acta de verificaciones finales sobre dev

La integración por avance rápido incorporó los tres commits originales y `a22efddbf161cdff20cd33d7eb4af61c8710dde1` (`fix: validate dashboard and reports integration`). Sobre dev se repitieron satisfactoriamente compilación Release (cero advertencias/errores), **82 unitarias y 105 de integración con SQL Server real**, cero omitidas/fallidas, **153 pruebas frontend**, TypeScript, lint y build de producción. Los TRX finales tienen prefijo `phase07-dev-final`. Se mantiene la aserción de ausencia de cambios pendientes del modelo EF y el diff de entidades, persistencia, migraciones y dependencias permanece vacío.

Esta acta posterior cambia únicamente documentación, sin modificar el código verificado. El cierre publica dev y feature/phase-07-validation con seguimiento a origin, en el mismo commit que contiene esta acta; dev queda activa y el árbol de trabajo limpio. El hash exacto se comunica en el resumen final para evitar una referencia circular dentro del propio commit. La referencia original de Claude permanece en `937d4c8743b847d82629c0d86dd6762d905cbe69` y main en `7d9b81d66f3bce7a0d41db59635b11e18ce2a24e`.
