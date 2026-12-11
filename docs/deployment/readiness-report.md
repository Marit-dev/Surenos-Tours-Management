# Preparación de producción y demostración — 11 de diciembre de 2026

## Resultado y alcance

Publicación local de mismo origen preparada y ejecutada en Production con HTTPS, React compilado y SQL Server persistente. El acceso manual del administrador de demostración fue comprobado en Microsoft Edge. No se ha desplegado en Internet ni contratado infraestructura. No se modificaron datos empresariales, reglas de negocio, entidades, configuración EF ni migraciones existentes.

Rama de trabajo: `feature/production-readiness`, basada en `59982c386b3ceb9a73f2daf80fcb41fc6801ad12`. Al terminar la preparación inicial los cambios estaban sin commit. El cierre autorizado por PROMPT 26 se registra al final de este informe; main queda fuera de la integración.

## Implementación

- `scripts/Publish-Application.ps1`: compilación frontend aislada, publicación Release, archivos estáticos y bundle opcional de las migraciones existentes. El destino debe ser nuevo y no se aplican migraciones durante la publicación.
- Hosting: fallback SPA que excluye `/api`, preservación de 404/405, health de proceso y readiness SQL, cabeceras de seguridad, claves Data Protection persistentes y confianza explícita en proxies cuando se configuran.
- Cookies, autorización y CSRF existentes conservados. OpenAPI permanece limitado a Development. La API no ejecuta bootstrap ni migraciones durante el arranque web normal.
- Paquetes ASP.NET Core/Identity/EF y herramienta EF actualizados a 10.0.16 por el aviso de seguridad enlazado en la guía. La publicación autónoma incluye ambos runtimes 10.0.16. Sin nuevas dependencias frontend.
- Se retiraron tres textos internos de desarrollo sin rediseñar interfaces. Tailwind limita el descubrimiento de clases a src para obtener el mismo CSS en la compilación aislada.
- Herramienta de preparación de una base nueva e identificada para demo; reutilización del generador Phase07Evidence, con autorización explícita, comprobación de instancia/base y marca transaccional de ejecución única. No se almacena ninguna contraseña en archivos.

Artefacto validado: `.local/production-publish-final/`, ignorado por Git. Incluye ejecutable, runtimes, `wwwroot`, configuración pública, `web.config` y `efbundle.exe`. La aplicación está en `https://localhost:7443`; no requiere Vite para esta demostración.

## Compilación y pruebas

| Comprobación | Resultado |
| --- | --- |
| Compilación Release | Correcta, sin errores ni advertencias |
| Pruebas unitarias | 82 aprobadas |
| Integración, incluidas SQL Server real y hosting Production | 107 aprobadas, ninguna omitida |
| Frontend | 153 aprobadas en 16 archivos |
| Total | 342 aprobadas |
| TypeScript, lint y build frontend | Correctos; repetidos tras la validación HTTPS |
| Modelo EF | Sin cambios pendientes, comprobado también contra la base de demostración |
| Auditorías NuGet y npm | Sin vulnerabilidades detectadas en las comprobaciones de preparación |
| Revisión de cambios | `git diff --check` correcto; revisión de configuraciones y patrones de secretos sin hallazgos |

Los resultados backend están en los TRX locales `production-final` de ambos proyectos de pruebas, excluidos de Git. Se añadieron dos pruebas de hosting: rutas estáticas/SPA/API en Production y SQL real con cookies seguras, CSRF y acceso autenticado a dashboard/reportes. Se corrigió durante la preparación un fallback que inicialmente alteraba respuestas 405; la suite final valida su preservación.

## Verificación de la publicación

La comprobación HTTPS por API validó login/logout de ambos roles, cookies `__Host-` Secure/HttpOnly/SameSite Strict, rechazo sin CSRF, autorización de usuarios y capacidades de demo, dashboard y cuatro reportes, 404 de API/archivos inexistentes y 405 de métodos incorrectos. La repetición de carga se rechaza con 409. Los encabezados reenviados de un cliente no confiable no cambian el tratamiento de la solicitud. Se comprobó una escritura financiera sintética de un centavo y su anulación en la base de demostración; no se modificaron datos reales.

En Edge se comprobó visualmente la página de acceso sin advertencia TLS, la sesión de Administrator, dashboard poblado, navegación al reporte de servicios, carga directa de esa ruta y reporte de flujo de efectivo. Diciembre muestra 24 servicios y, en DOP, ingresos 81,039.00, gastos 43,192.00 y flujo neto 37,847.00, coincidentes entre dashboard y reporte. Se observaron composiciones a ancho de escritorio y de ventana reducida; no se completó en esta sesión una revisión móvil exhaustiva.

### Certificado local

Windows contiene el certificado localhost confiable SHA-1 `9834561AF1A7F52EE562B0F38C4024C1FE6EB6C2`, emitido el 11 de diciembre de 2026. Una instancia nueva de la publicación presenta esa misma huella y SHA-256 `18ED8BC3AE68AA01C37033A7C5E3D9EB84C5F1B04B1316DB63990D8A42252B3D`. La conexión TLS 1.3 con validación estricta pasó; acceso HTTP 200 y readiness Healthy. Edge mostró explícitamente «Connection is secure».

La huella SHA-256 del PEM público anterior coincidía con el certificado antiguo comunicado por el usuario. No había un PFX ni una selección explícita en appsettings, launchSettings, Vite, scripts o variables de entorno revisadas que forzara ese certificado. Al investigar, la instancia anterior ya estaba detenida: no es posible atribuir retrospectivamente su estado en memoria. Arrancar una instancia nueva tomó el certificado renovado sin cambios de configuración de producción. Se actualizó exclusivamente el PEM público local de las pruebas, ignorado por Git. Nunca se omitió la validación TLS.

El navegador integrado del chat seguía mostrando un error de autoridad de certificado; su confianza no quedó validada. La demostración se verificó en Edge, que es un navegador independiente. No se atravesó ninguna advertencia de seguridad.

## Datos sintéticos y contraste

Inspección final de la base aislada: 30 clientes, 8 conductores, 10 vehículos, 90 servicios, 8 categorías, 62 ingresos, 73 gastos, 70 cuentas por cobrar y 20 por pagar; una única marca de carga. Los ingresos incluyen el movimiento de un centavo posteriormente anulado; los gastos incluyen los pagos de cuentas. Los movimientos anulados están excluidos de indicadores. Las 70 cuentas por cobrar se generaron únicamente al confirmar servicios.

| Septiembre–diciembre de 2026 | DOP | USD |
| --- | ---: | ---: |
| Ingresos vigentes | 246,727.50 | 2,741.33 |
| Gastos vigentes | 219,230.75 | 1,833.50 |
| Flujo neto | 27,496.75 | 907.83 |
| Saldo actual por cobrar | 259,950.00 | 3,297.27 |
| Saldo actual por pagar | 78,475.00 | 1,288.00 |

Se contrastaron sumas Decimal de movimientos y cuentas con dashboard/reportes, separación monetaria, estados y estabilidad de totales entre páginas. Hay 81 servicios en ese período y 90 en total: nueve pendientes están programados para enero de 2027. Hay 33 próximos trayectos. Las fechas de auditoría y transiciones conservan el instante real de preparación; no se simularon ejecuciones históricas mediante SQL.

## Limitaciones y pasos externos pendientes

- El control automatizado nativo de Edge no pudo volver a activar la ventana después de revisar los dos reportes mencionados. No se declara completada la navegación visual de todos los módulos ni del rol Administrative en esta publicación; ambos roles y los cuatro reportes sí pasaron las comprobaciones HTTPS por API y la regresión automatizada.
- La comprobación de IIS/proxy en infraestructura pública sigue pendiente. La revisión móvil prioritaria se completó en el cierre descrito abajo; la emulación no sustituye pruebas en dispositivos físicos.
- No se ha ensayado una restauración de respaldo SQL en un servidor externo. El procedimiento seguro está documentado y debe probarse con la infraestructura elegida.
- El suministrador temporal de credenciales solo es local y no forma parte del paquete. Sus contraseñas viven en memoria; detenerlo no elimina usuarios ni permite recuperar contraseñas desde sus hashes. No restablecer cuentas para repetir una demostración.
- Para publicar se requieren servidor autorizado, SQL Server persistente, identidad del servicio, respaldos, dominio/DNS y certificado del dominio. Consultar [guía de despliegue](README.md) y [demostración](demonstration.md). No se expone públicamente la base de demo ni se reutiliza como base empresarial.

Se conservan las políticas provisionales de transporte y finanzas documentadas en las fases anteriores, incluida la coordinación de escrituras con `SurenosTours.Operations`.

## Cierre de preparación — PROMPT 26

Se actualizó origin y se confirmó dev/origin/dev sin divergencias, ambos en el commit base indicado. Se revisó el diff de los archivos existentes y nuevos, incluidos hosting, guardas de demo, generador, scripts, pruebas, documentación y parches de dependencias. No se modificaron reglas de negocio, entidades, configuración EF, snapshot ni migraciones. No se requirieron correcciones funcionales durante este cierre.

### Revisión móvil

Se completó en Microsoft Edge con emulación responsive de 400 píxeles para dashboard, navegación y servicios, y 320 píxeles para finanzas. Se comprobó apertura del menú, navegación a servicios con cierre del menú, indicadores operativos/financieros, gráfico, formulario nuevo sin guardar, filtros de ingresos/gastos, cuentas por cobrar/pagar, ficha de cuenta con saldo y progreso y categorías. Las tarjetas y campos se reorganizan; las tablas conservan su contenedor con desplazamiento horizontal. No se observaron bloqueos ni cortes críticos de acciones. Se restauró la vista de escritorio y se cerraron DevTools. No se escribieron registros para esta revisión. La cobertura es una revisión prioritaria de presentación, no una certificación en todos los teléfonos.

### Preservación y reinicio

Se detuvo exclusivamente el proceso de la publicación local y se inició nuevamente con `scripts/Start-Demo.ps1 -PublishPath .local/production-publish-final`. Antes y después se consultó la misma base `SurenosTours_Demo_<GUID>` del manifiesto ignorado. Los conteos permanecieron en 30/8/10/90/8/62/73/70/20 para clientes/conductores/vehículos/servicios/categorías/ingresos/gastos/cuentas por cobrar/pagar, con una sola marca de carga y modelo sin cambios pendientes.

Una huella SHA-256 local de Id/PasswordHash/SecurityStamp antes y después confirmó que ambas cuentas conservaron las credenciales; los hashes de contraseña no se imprimieron ni versionaron. Hay una cuenta activa Administrator y una Administrative. La sesión de Edge seguía mostrando reportes autenticados después del reinicio. No se volvió a ejecutar seed, bootstrap ni migraciones. La aplicación se deja disponible para la presentación.

Tras reiniciar: TLS validado con el certificado localhost renovado, SPA `/inicio`, `/servicios` y `/reportes/servicios` con 200, `/health` y `/health/ready` con 200, API privada sin sesión con 401, API/assets desconocidos y OpenAPI Production con 404. Autenticación, cookies y rechazo CSRF siguen cubiertos por la suite Production repetida contra SQL Server real.

### Regresión y seguridad

Release: cero errores y advertencias. 82 pruebas unitarias + 107 de integración aprobadas, ninguna omitida; resultados locales `production-closure`. Las 153 pruebas frontend, TypeScript, lint y build también se repitieron satisfactoriamente. Total: 342. Después de integrar por avance directo en dev se repitió Release, las 189 pruebas backend con SQL real (`production-dev-final`), las 153 frontend, TypeScript, lint y build: todo correcto, sin omisiones.

Se verificó que los archivos versionables no contengan PFX/PEM privados, claves privadas, credenciales, conexiones sensibles, manifiestos locales, dependencias ni compilaciones. Los certificados, claves, publicaciones, huellas de preservación y TRX permanecen ignorados. `git diff --check` sin errores; los avisos informativos de LF/CRLF no implican modificaciones de configuración Git.

El generador se revisó sin ejecutarlo otra vez sobre el conjunto existente. Sus comandos de creación y carga están documentados para **una base nueva**, con contraseña oculta, identidad de instancia/base y guardia transaccional de ejecución única. [Inicio y parada de la demo existente](demonstration.md#iniciar-y-detener-la-demostración-existente) y [alojamiento externo, capacidades y compatibilidad](hosting-options.md) documentan el procedimiento de operación. Las estimaciones de recursos no provienen de una prueba de carga.

### Registro de integración

Commit de implementación e integración por avance directo: `d1a534923626ea3a22e1d7d5d2915be917b8e872` (`feat: prepare production hosting and isolated demonstration`). feature/production-readiness se publicó con seguimiento antes de integrar; dev no presentaba cambios concurrentes ni conflictos. Las verificaciones finales sobre dev se ejecutaron sobre ese mismo árbol de código. El commit documental posterior únicamente registra estos resultados; su hash se obtiene con `git log -1` y se comunica en el cierre.

Las dos ramas se publican con el cierre documental y se deja dev activa con árbol limpio. main no se modifica; no se fuerza ningún push ni se eliminan ramas. La inspección posterior a la integración sigue mostrando todos los conteos conservados, `pendingModelChanges=false` y readiness Healthy. Los assets de la publicación activa coinciden con los del build final de frontend. La aplicación preparada continúa en ejecución; no se contratan servicios ni se realiza despliegue externo.
