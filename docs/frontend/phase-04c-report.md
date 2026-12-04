# Fase 04C — Frontend de catálogos administrativos

Cierre revisado al 4 de diciembre de 2026. Base dev: 8d4a531d6471522d1cdea18b879c95a76b6c9bf9 (Fase 04B integrada). Implementación en feature/frontend-administrative-catalogs; integración autorizada en dev. Sin despliegues.

## Implementación

Doce rutas para listados, registro, ficha y edición de clientes/conductores/vehículos, integradas con los quince endpoints existentes. Cambio de estado mediante diálogo. Misma identidad visual y componentes de Usuarios; sección OPERACIONES visible para Administrator y Administrative. Usuarios continúa reservado a Administrator. Sin campos adicionales, DELETE, servicios ni finanzas.

Se comparten configuración, tipos, formulario, tabla, ficha, diálogo y consultas. Se reutiliza api.ts; no hay otro cliente HTTP. Manejo de 401/403/409, errores asociados a campos, conservación de datos y guard de doble envío. Búsqueda en servidor con espera de 300 ms, cancelación, estado y página en URL, conteo filtrado y corrección de página fuera de rango tras mutaciones.

Detalles y contratos: [catalogs-integration.md](catalogs-integration.md). Inventario visual: [evidencias](../evidence/catalogs/README.md).

## Verificaciones automáticas

- Backend Release: compilación correcta, cero errores/advertencias; 106 pruebas (41 unitarias y 65 integración) aprobadas, cero fallos/omisiones. SQL Server real habilitado mediante fixture temporal y conexión opt-in hacia master. Se ejecutaron todas las pruebas existentes.
- Frontend: 43 pruebas aprobadas en seis archivos (13 existentes y 30 nuevas), cero fallos. TypeScript estricto, lint y build satisfactorios.
- jsdom 31.0.1, compatible con Node 24.19.0 instalado, se añade exclusivamente para pruebas DOM. React, Vite, Tailwind, TypeScript y demás dependencias de producción permanecen en sus versiones existentes. Instalación auditada: cero vulnerabilidades reportadas.
- Backend, esquema, snapshot y migraciones sin cambios de esta fase. El logo y la paleta no se modifican.

## Navegador y datos aislados

API en 5086 y frontend en 5186, con base nueva SurenosTours_Phase04C y sufijo aleatorio. Se sembraron trece registros identificados como pruebas por catálogo y un servicio/trayecto pendiente exclusivamente como fixture para comprobar conflictos; no se implementó una interfaz de servicios. Dos cuentas temporales cubren los roles del proyecto. Contraseñas aleatorias solo en memoria, con inicio de sesión manual y suministro temporal loopback sin logs ni caché de credenciales.

La primera página auxiliar de credenciales se agotaba en la apertura inicial. Se corrigió únicamente esa herramienta local ignorada para permitir recargas durante 30 minutos. El navegador oculta contraseñas a la automatización, por lo que el usuario inició sesión manualmente; no se extrajeron ni compartieron valores reales en el chat. No se modificaron datos o contraseñas de SurenosToursManagementDev.

### Administrator — comprobaciones completadas

| Flujo | Clientes | Conductores | Vehículos |
| --- | --- | --- | --- |
| Creación real desde React y consulta | Correcto | Correcto | Correcto |
| Edición y persistencia al recargar | Correcto | Correcto | Correcto |
| Desactivar y reactivar mediante diálogo | Correcto | Correcto | Correcto |
| Segunda página, búsqueda global y total | Correcto | Correcto | Correcto |
| Filtros activo/inactivo y conservación en URL/recarga | Correcto | Correcto | Correcto |
| Rechazo con operaciones abiertas (409) | Correcto | Correcto | Correcto |
| Validación de formulario | Obligatorios y correo inválido | Cuatro obligatorios | Capacidad cero |
| Placa duplicada con formulario conservado | No aplica | No aplica | Correcto (409 real) |
| Listado adaptable sin desbordamiento exterior | Correcto | Correcto | Correcto |

Diecinueve capturas guardadas. Los formularios de ejemplo usados solo para evidencia se cancelan sin guardar. Las operaciones reales usan nombres explícitos de prueba y no representan clientes o activos de la empresa.

### Administrative — comprobaciones completadas

El usuario inició sesión manualmente con la segunda cuenta temporal. Mi cuenta confirmó el perfil Personal administrativo y el estado activo. Se crearon desde React un cliente, un conductor y un vehículo; se consultaron, editaron y recargaron sus fichas, comprobando la persistencia. Los tres se desactivaron y reactivaron mediante los diálogos reales. El cliente se creó sin correo opcional; la placa del vehículo se normalizó a mayúsculas según el contrato.

En vehículos se comprobó además el filtro combinado por placa/estado: una coincidencia al desactivar, cero al reactivar conservando el filtro inactivo y una al seleccionar activos. El retorno desde la ficha mantuvo los filtros. Al terminar había quince registros por catálogo (trece sembrados y dos creados por la interfaz), todos exclusivamente sintéticos.

El menú de Administrative contiene los tres catálogos y no ofrece Usuarios. El acceso directo a /usuarios muestra la denegación existente. El cierre de sesión terminó en acceso con confirmación visible. Los tres formularios móviles y los tres listados se comprobaron sin desbordamiento exterior a 390 px. Las validaciones exhaustivas, conflictos y paginación de la matriz anterior se ejecutaron con Administrator; no se atribuye su repetición completa al segundo rol.

## Límites y cierre

No hay cambios backend ni reglas nuevas de asignación; las limitaciones de Fase 05 continúan según Fase 04B. La validación de frontend complementa al servidor y no garantiza unicidad o permisos por sí sola. No se añaden pruebas automáticas de navegador externas: los pasos reales se ejecutan por la herramienta de navegador y los casos automatizados React por Vitest/jsdom.

No quedaron comprobaciones de navegador bloqueadas por autenticación. Las escrituras se ejecutaron realmente con ambos roles. Las pruebas DOM automatizadas no sustituyen estas comprobaciones ni constituyen una suite externa de navegador persistida.

Se cerró la sesión y pestaña de QA, se restableció el tamaño del navegador y se detuvieron API, Vite, suministro local de credenciales y fixture. Se eliminó exclusivamente la base temporal cuyo nombre verifica prefijo y GUID, y se retiró su archivo de conexión ignorado. El primer intento de limpieza no pudo conectar a SQL desde el sandbox; la misma operación autorizada concluyó correctamente fuera de él. Las credenciales aleatorias desaparecen al detener los procesos; nunca se escribieron en archivos ni se capturaron. Los avisos de ASP.NET Antiforgery sobre sustitución de cabeceras de caché durante QA corresponden a la protección no-cache/no-store y no impidieron ninguna operación.

## Inventario de cambios

Archivos modificados: README.md, frontend/README.md, frontend/package.json, frontend/package-lock.json, frontend/src/App.tsx, frontend/src/components/Icon.tsx, frontend/src/features/auth/SessionGate.tsx, frontend/src/index.css, frontend/src/layouts/AppLayout.tsx, frontend/src/pages/HomePage.tsx, frontend/src/pages/LoginPage.tsx y frontend/src/services/api.ts.

Archivos nuevos: frontend/src/types/catalogs.ts; frontend/src/services/catalogs.ts y catalogs.test.ts; frontend/src/features/catalogs/CatalogListPage.tsx, CatalogFormPage.tsx, CatalogDetailPage.tsx, useCatalogs.ts, model.ts, model.test.ts y catalogs.test.tsx; docs/frontend/catalogs-integration.md; este informe; docs/evidence/catalogs/README.md y las diecinueve imágenes inventariadas allí.

Los auxiliares de QA permanecen fuera del versionado bajo .local/, junto a dependencias, compilaciones y resultados de pruebas ignorados. No se incluye configuración local, contraseñas, cookies, tokens ni secretos entre los cambios. Las capturas contienen solo datos sintéticos y las iniciales de cuentas de prueba.

## Revisión de cierre e integración

Se revisaron los 44 archivos de la entrega (12 modificados y 32 nuevos) respecto de dev, incluyendo los archivos inicialmente sin seguimiento, contratos y DTO reales de los quince endpoints, protección CSRF del cliente existente, permisos de ambos roles, validaciones, cancelación de lecturas, paginación filtrada, errores y guardas de envío duplicado. No se identificaron problemas críticos. Backend, esquema, snapshot, migraciones y logo permanecen intactos; CSS conserva la paleta, tipografía y estilos aprobados y añade únicamente el icono de ficha y desplazamiento del menú.

Las diecinueve capturas fueron inspeccionadas individualmente: contienen registros sintéticos identificados como Prueba/TEST, teléfonos 000, correos example.test y cuentas de QA. No contienen credenciales, cookies, tokens ni información personal real. Algunas capturas presentan compresión y la de listado de vehículos muestra solo la ventana visible; siguen siendo evidencia real, sin modificaciones de contenido.

Se repitieron compilación Release (cero advertencias/errores), 41 pruebas unitarias y 65 de integración con SQL Server real, todas aprobadas sin omisiones. Las fixtures solo crean y eliminan bases nuevas con GUID, mediante conexión opt-in a master. Se repitieron las 43 pruebas frontend, TypeScript, lint y build, todos satisfactorios. La compilación inicial dentro del sandbox terminó sin diagnósticos; la misma compilación fuera de esa restricción fue satisfactoria. No hubo pruebas fallidas. npm audit reportó cero vulnerabilidades; jsdom es la única dependencia directa nueva, solo de desarrollo, con paquetes del registro oficial y lockfile íntegro.

La revisión de rutas excluidas y patrones de secretos no produjo coincidencias entre los archivos de la entrega. No se versionan auxiliares de QA, conexiones locales, dependencias, compilaciones ni resultados TRX. git diff --check satisfactorio. El entorno de navegador temporal ya estaba retirado; no se modificaron datos reales ni se reabrieron cuentas de desarrollo.

## Trazabilidad de Git

La referencia de implementación se identifica por el mensaje `feat: implement administrative catalogs frontend`, sobre la base 8d4a531d6471522d1cdea18b879c95a76b6c9bf9. Se actualizaron las referencias de origin antes del cierre: dev y origin/dev coincidían con esa base y la rama frontend aún no existía en el remoto. main permanece en 7d9b81d66f3bce7a0d41db59635b11e18ce2a24e.

El procedimiento de publicación exige conservar la rama feature, integrarla en dev exclusivamente mediante avance rápido, repetir las comprobaciones completas sobre dev y publicar dev mediante push normal. Ante cambios concurrentes el push debe rechazarse, sin force push ni reescritura. El hash definitivo, la igualdad de referencias locales/remotas, las verificaciones finales sobre dev y el estado limpio del árbol se comprueban al finalizar y se entregan con el resultado de cierre. No hay integración en main ni eliminación de ramas.
