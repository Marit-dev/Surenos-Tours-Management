# Fase 06B — Frontend financiero

Revisión del 6 de diciembre de 2026. Rama `feature/frontend-financial-management`, basada en dev `51af708dc552980960e9ad62c8152e0aa141aee4`. La implementación inicial se entregó sin commits ni publicación. El cierre posterior fue autorizado expresamente; se documenta al final de este informe.

## Alcance implementado

Ingresos, gastos, cuentas por cobrar, cuentas por pagar y categorías de gastos con los 22 endpoints reales. Filtros y paginación en servidor, formularios, fichas, selección paginada de referencias, abonos parciales/completos, historial y anulaciones autorizadas. El servicio enlaza a su cuenta real. Se conserva la identidad corporativa; las finanzas incorporan importes destacados, tarjetas, progreso y fichas de saldo diferenciadas, sin indicadores globales inventados.

La implementación se concentra en `frontend/src/features/finance`, tipos y servicio financiero, tres archivos nuevos de pruebas y conexiones mínimas con rutas, navegación, iconos, mensajes y estilos. Backend, esquema, snapshot, migraciones, archivos de dependencias y arquitectura existentes permanecen sin cambios. [Decisiones y contratos de integración](finance-integration.md).

## Compilación backend

Compilación Release de `SurenosTours.sln` correcta, cero errores y cero advertencias. No se modifica código backend durante esta fase.

## Pruebas backend y SQL Server real

167 pruebas aprobadas: 71 unitarias y 96 de integración, cero fallidas y cero omitidas. Se habilitó explícitamente `SURENOS_TEST_SQLSERVER` contra SQL Server local mediante autenticación integrada y bases aisladas de las fixtures. Los TRX `phase06b-backend` permanecen en TestResults, ignorado por Git. La prueba de persistencia confirma `HasPendingModelChanges() == false`.

## Pruebas frontend

137 pruebas aprobadas en doce archivos: las 93 existentes más 44 nuevas. Cubren los 22 contratos, enumeraciones financieras, filtros de servidor, conservación de `false` en consultas, fechas y zonas, validación decimal, cálculo seguro de estimaciones, permisos, selección paginada, categorías, creación de obligaciones sin gasto adicional, doble envío, parcial/completo, sobrepago, anulación con versión del movimiento, actualización del historial, 409 sin reenvío ni sustitución de versión, y resultado incierto con revisión explícita. Última ejecución completa posterior al ajuste del texto de paginación: 137/137.

## TypeScript

`npm run typecheck`: correcto, TypeScript estricto. No se agregan tipos `any` al código financiero.

## Lint

`npm run lint`: correcto.

## Build frontend

`npm run build`: correcto. CSS 50.16 kB y JavaScript 422.75 kB antes de gzip. No se agregan paquetes ni se modifican archivos de dependencias.

## Navegador real y entorno aislado

API 5086 y Vite 5186 ejecutados exclusivamente contra una base nueva `SurenosTours_Phase06B_<GUID>`. Dos cuentas sintéticas con contraseñas aleatorias en memoria, suministradas mediante una página loopback temporal sin registro de valores. El usuario inició sesión manualmente con ambos roles. No se usaron credenciales del administrador permanente ni se modificó SurenosToursManagementDev.

| Escenario real | Resultado observado |
| --- | --- |
| Categoría | Creación de Categoría UI de prueba, consulta y selección mediante búsqueda de servidor |
| Ingreso independiente | USD 25.50, fecha/hora local correcta, ficha y listado reales |
| Gasto independiente | DOP 150.75, categoría activa real, ficha y listado reales |
| Confirmación del servicio sintético | Cuenta por cobrar DOP 103 creada y navegación desde el enlace real del servicio |
| Cobro parcial | DOP 40; saldo oficial DOP 63, historial de un movimiento |
| Cobro completo | DOP 63; saldo cero, dos movimientos, estado Pagada y acción de abono retirada |
| Obligación independiente | USD 200; saldo inicial 200, historial vacío, vencimiento literal 2026-12-05 marcado vencido |
| Pago parcial | USD 60; saldo oficial USD 140 y estado Parcialmente pagada |
| Pago completo | USD 140; saldo cero, total pagado USD 200 y dos gastos en historial |
| Anulación Administrator | Anulación motivada del cobro DOP 40; saldo recuperado DOP 40, movimiento conservado como anulado |
| Administrative | Perfil Personal administrativo confirmado; lectura financiera y cobro DOP 10 permitidos; saldo posterior DOP 30 |
| Restricciones visuales de Administrative | Sin Usuarios ni botones de anulación en cuenta/historial y ficha del gasto; autorización HTTP complementada por pruebas backend |
| Separación de monedas | Cuenta por cobrar DOP y obligación USD separadas; abonos fijan la moneda de cada cuenta |
| Móvil | Viewport 390 × 844; contenido apilado, ancho útil y scrollWidth 375, sin desbordamiento horizontal del documento |
| Persistencia SQL tras UI | Una cuenta por cobrar, una por pagar, cuatro ingresos (uno anulado), tres gastos; cada descripción registrada una sola vez y cero cuentas por cobrar duplicadas |

Los movimientos de cuenta conservan asociación canónica por cuenta, con `TransportServiceId` directo nulo. El cobro adicional de Administrative explica la diferencia entre las capturas de saldo DOP 40 y el saldo final DOP 30. Las capturas representan momentos distintos del mismo recorrido.

18 capturas reales en [docs/evidence/finance](../evidence/finance/README.md), revisadas visualmente. Solo contienen nombres, referencias, cuentas e importes sintéticos. No se capturan la página de suministro ni contraseñas, cookies o tokens. Algunas capturas de formularios/fichas muestran la sección desplazada; las móviles documentan cabecera y saldo por separado. La corrección final de concordancia en el pie de paginación no altera sus flujos ni composición.

Se cerraron ambas sesiones de prueba desde la interfaz. Se detuvieron API, Vite, suministrador y fixture propios, se eliminó exclusivamente la base temporal cuyo prefijo y GUID fueron validados y se retiró su metadata local. Verificación final: puertos 5086, 5087 y 5186 sin listener propio y metadata de la base ausente. Los scripts auxiliares quedan bajo `.local/`, ignorados, sin valores de credenciales escritos.

## Limitaciones y observaciones

- No se añaden indicadores globales, conversiones, exportaciones ni dashboards financieros; los contratos existentes no se amplían para estética.
- Los importes JSON siguen siendo números. Cuentas fuera del límite seguro de centavos de la interfaz no permiten abonos; ver integración.
- El bloqueo de duplicados del formulario y la comprobación de resultado incierto no sustituyen una clave de idempotencia persistente entre sesiones. Se conserva la autoridad y coordinación transaccional del backend.
- Las restricciones provisionales de anticipos pendientes e ingresos adicionales directos al servicio siguen vigentes y visibles en el formulario de ingreso.
- Las carreras concurrentes, 409, resultado incierto y denegación HTTP se verifican mediante pruebas automatizadas; no se fabricaron fallos de red ni carreras manuales en el navegador. Las anulaciones directas de cuentas y estados anulados se cubren automáticamente; el recorrido manual anuló un cobro y comprobó su saldo.
- El primer Vite ejecutado en el entorno restringido no era accesible desde el navegador. Reiniciar únicamente el servidor local fuera de ese entorno resolvió el acceso; no se modificaron firewall, autenticación ni código para ello.
- Se observaron logs secundarios de `OperationCanceledException` en el manejador de errores al cancelar lecturas. Los recorridos y escrituras completaron correctamente; se conserva como observación de diagnóstico para revisión posterior, sin ampliar esta fase ni cambiar backend.

## Revisión de secretos, alcance y Git

Revisados cambios y archivos nuevos: sin credenciales reales, tokens de sesión, cookies, conexiones locales, artefactos ni dependencias incorporados. Los literales de versiones en pruebas son datos sintéticos, no credenciales. `.local`, TestResults, bin/obj, node_modules y dist continúan ignorados. `git diff --check` correcto. El diff de backend, database y dependencias es vacío.

Al entregar la implementación inicial, la rama activa era `feature/frontend-financial-management`, HEAD base `51af708dc552980960e9ad62c8152e0aa141aee4`, con cambios pendientes de commit. Ese estado histórico se sustituye por el cierre siguiente. Main conserva `7d9b81d66f3bce7a0d41db59635b11e18ce2a24e`.

## Cierre autorizado de Fase 06B

Se revisaron los 47 archivos de la entrega, incluidos todos los archivos nuevos y las 18 capturas. Las cinco interfaces corresponden a los 22 contratos existentes. Cobros y pagos utilizan una sola petición y la versión de su cuenta; las anulaciones usan la versión del recurso anulado. Se mantienen permisos, CSRF, separación de monedas, fechas de Santo Domingo, vencimientos literales y bloqueo de reenvíos tras conflictos o resultados inciertos. No se identificaron problemas críticos. Se conservan todas las limitaciones anteriores, incluidos precisión JSON, idempotencia entre sesiones y diagnóstico de solicitudes canceladas; no se implementan nuevas funcionalidades durante el cierre.

### Comprobaciones previas a integrar

| Comprobación repetida | Resultado |
| --- | --- |
| Compilación backend Release | Correcta, cero advertencias y errores |
| Backend unitarias | 71/71 aprobadas |
| Backend integración con SQL Server real | 96/96 aprobadas, cero omitidas |
| Modelo EF respecto de migraciones | Sin cambios pendientes, aserción de persistencia aprobada |
| Frontend | 137/137 aprobadas en doce archivos |
| TypeScript | Correcto |
| Lint | Correcto |
| Build frontend | Correcto |
| Diff de backend, database y dependencias | Vacío |
| Secretos y archivos locales versionables | Sin hallazgos |
| Capturas | 18, exclusivamente datos sintéticos |
| `git diff --cached --check` | Correcto |

TRX del cierre previo a integración: prefijo `phase06b-close`, local e ignorado por Git. Las fixtures crean y retiran sus propias bases SQL; no se modifican datos reales. No se repiten recorridos manuales ya validados porque el cierre no modifica código funcional.

### Integración y publicación

Commit de entrega: `feat: implement financial management frontend`. Su identificador se obtiene con `git log -1 --format=%H --grep="^feat: implement financial management frontend$"` y se entrega también en el resumen final del cierre.

La publicación se limita a `feature/frontend-financial-management` y `dev`, con seguimiento a sus respectivas ramas de origin. Se comprueban referencias remotas nuevamente antes de integrar y publicar; se utiliza avance rápido (`--ff-only`), sin sobrescribir historia. El estado de cierre requerido es ambas ramas en el mismo commit, dev activa y árbol limpio. Las comprobaciones completas se repiten sobre dev antes de publicarla; los resultados definitivos y hashes se comunican tras verificar las referencias publicadas.

No se modifica, integra ni elimina `feature/dashboard-reports`, donde existe trabajo concurrente desde otra computadora. En la consulta remota inicial esa rama no estaba publicada; su ausencia no se interpreta como permiso para crearla o tocarla. No se integra en main, no se eliminan ramas ni se utiliza force push.
