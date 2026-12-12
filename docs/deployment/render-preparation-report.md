# Cierre de preparación para Render — Prompts 28 y 29

**Cierre externo Prompt 31:** el servicio Starter está disponible en https://surenos-tours-management.onrender.com. Se resolvió el bucle HTTPS mediante el modo acotado de Render; SQL, cuenta pública, carga sintética y persistencia tras redeploy están verificados. Véase el [informe público definitivo](render-public-validation.md). Los estados pendientes y métricas locales que siguen son históricos, no el estado actual del alojamiento.

**Actualización Prompt 31:** la estrategia vigente es [Render Starter + MonsterASP.NET SQL Server](render-monster.md), que reemplaza Azure/Render Free para el despliegue académico. La conexión a `db87223` se verificó con TLS validado desde Windows y Linux; inicialmente no contenía tablas. Se aplicaron las dos migraciones existentes y se verificaron 19 tablas. Después del suministro privado se creó mediante el bootstrap oficial **1 usuario Administrator activo**, con **2 roles** y **0 cargas sintéticas**. Las contraseñas privada y pública son distintas y las variables sensibles de Render están protegidas con DPAPI fuera de Git. Las pruebas relevantes del destino y proxy aprobaron 13 casos. El despliegue espera el servicio Starter, su URL real y la configuración verificada del proxy. El historial y las métricas locales siguientes se conservan como evidencia previa; no son evidencia de despliegue externo.

Fecha de validación: **12 de diciembre de 2026**. **Las comprobaciones locales críticas son satisfactorias.** Docker, ejecución Linux, límite de 512 MiB, SQL cifrado y revisión visual quedaron completados. No se ha creado ningún recurso Azure/Render ni existe una URL pública validada. Las referencias al bloqueo de Docker/navegador del registro anterior, conservado al final, son históricas y quedan superadas por este cierre.

## Resultado de Docker y recursos

| Comprobación local | Resultado |
| --- | --- |
| Motor | Docker Desktop 29.7.2, WSL2, Linux amd64, cgroups v2 |
| Build multietapa | Correcto: restauración npm/NuGet, Vite y publicación Release .NET |
| Imágenes base | Node 24.19.0 bookworm-slim; SDK 10.0.400 noble; ASP.NET 10.0.16 noble, todas descargadas satisfactoriamente |
| Imagen final | `surenos-tours:render-validation`, **128 986 846 bytes / 123.01 MiB** |
| Digest local | `sha256:fdb1cfe0f84bc5ff8eb05ec4d0c23fc39847e67b564211538eebaddd1f8974dd` |
| Usuario | `app`, UID/GID 1654, no privilegiado |
| Puerto dinámico | `PORT=18080`; Kestrel escucha en `0.0.0.0:18080` |
| Límite de contenedor | `--memory 512m --memory-swap 512m`, 536 870 912 bytes |
| Reposo inicial | 37.2 MiB |
| Carga sintética completa | 141.5 MiB observados |
| API: login, dashboard y cuatro reportes | 151.9 MiB observados |
| Mayor working set observado | **162.1 MiB / 31.66%**, en 359 muestras por `docker stats --no-stream` |
| Reposo caliente | Aproximadamente 109–143 MiB según etapa; última muestra manual 142.7 MiB |
| Reinicio controlado hasta HTTPS+SQL listo | **2998 ms**, con imagen ya disponible y SQL activo |
| OOM / presión de límite / reinicios automáticos | 0; `oom`, `oom_kill`, `memory.events.max` y RestartCount en cero |

El límite del heap administrado de 256 MiB **no se usó como medida de memoria total**. Las métricas proceden del contenedor real, no del proceso Windows. El máximo es observado por muestreo, no una garantía de máximo absoluto bajo cualquier carga. Se consultó también `memory.peak` del cgroup después del reinicio; este contador se reinició con el proceso y no reemplaza el registro de la primera ejecución.

Son resultados locales: no se aplicó límite de CPU a 0.1 y Docker disponía de 12 CPU lógicas. SQL Server y los proxies auxiliares se ejecutaron por separado; su memoria no se atribuye a la aplicación de Render. No se garantiza el mismo arranque/rendimiento con latencia Azure, CPU Free y suspensión del proveedor. Repetir allí estas mediciones.

## Aislamiento, HTTPS y persistencia

La demostración original estaba detenida por el reinicio de Windows y se volvió a iniciar con `scripts/Start-Demo.ps1` y `.local/production-publish-final`, sin migrar, sembrar ni cambiar credenciales. Continúa en `https://localhost:7443`.

La vista previa Windows anterior conservaba contraseñas efímeras únicamente en memoria/pipe; el reinicio eliminó ese suministrador. Se inspeccionó su procedimiento y se preservó su base `SurenosTours_Demo_e72822461ac943dcae0ee0376b58242a`, sin bootstrap, reset ni nueva carga. No se intentó reconstruir sus contraseñas. La validación actual de 7444 corresponde a **otra instancia explícita**, no a una modificación de esa base.

Se creó SQL Server 2022 de validación en una red Docker local y una base completamente nueva, `SurenosTours_Demo_cced6352373845f6991e2f0ea28c82c5`. Se aplicaron las migraciones existentes y el bootstrap oficial una sola vez a esa base nueva. El runtime usa un usuario SQL de lectura/escritura, sin DDL. Sus credenciales nuevas y las del operador/visitante se conservan localmente con DPAPI, excluidas de Git, sin valores en comandos/logs versionados.

La conexión utiliza **`Encrypt=True;TrustServerCertificate=False`** y una CA de prueba montada únicamente como raíz de confianza del proceso Linux (`SSL_CERT_FILE`). SQL fuerza TLS. No se modificaron almacenes de confianza Windows ni se aceptaron certificados inválidos. Nginx termina HTTPS con el certificado localhost ya confiable, SHA-1 `9834561AF1A7F52EE562B0F38C4024C1FE6EB6C2`; la aplicación solo confía en la IP exacta del proxy de esta red. El salto HTTP interno es equivalente al mecanismo TLS/proxy previsto, sin habilitar confianza universal.

Se detectaron demoras de conexión de localhost IPv6 durante los primeros probes: el plazo local de 2 s expiraba aunque el proceso estaba en ejecución. Se añadió un relay TCP **solo de loopback IPv6** hacia el mismo terminador TLS; no cambió certificados, esquema, permisos ni código funcional. Después del ajuste, HTTPS, autenticación y SQL respondieron correctamente. Ese arnés es exclusivamente local y no se debe copiar al despliegue externo.

El perfil de presentación creó por API 30 clientes, 8 conductores, 10 vehículos, 90 servicios, 8 categorías, 61 ingresos, 73 gastos, 70 cuentas por cobrar y 20 por pagar. Los movimientos incluyeron confirmaciones, cobros, pagos y anulaciones Administrator sobre registros ficticios, respetando contratos y transacciones reales. Se verificaron saldos y separación DOP/USD. `--verify-only` se ejecutó después del reinicio y nuevamente después de las pruebas de permisos: mismas cantidades, estados y resultados financieros, sin duplicar registros.

## Navegador y seguridad

Se utilizó **Microsoft Edge 158 InPrivate**, independiente de las cookies de la demostración 7443. Se comprobaron visualmente el bloque académico, correo/contraseña públicos, confirmación de copia, autorrelleno sin autologin, login real, logout con mensaje de éxito y nuevo login desde móvil. Dashboard, menú desplazable, servicios e ingresos resultaron legibles a **320 CSS px**. La marca, logo, colores y diseño aprobado se conservaron. No fue necesario rediseñar ni corregir código funcional en este cierre.

Hay **siete capturas reales locales**, revisadas una por una, en [docs/evidence/render-local](../evidence/render-local/README.md). Solo muestran datos ficticios y la credencial intencionalmente pública de la cuenta nueva. No contienen SQL, contraseñas del operador, cookies, tokens, material privado de certificados ni personas reales. Las móviles son emulación de navegador, no un dispositivo físico. Los 401 de `auth/me` previos al login/salida son esperados; el login y las consultas autenticadas posteriores devolvieron 200.

Se ejecutaron además **60 comprobaciones sobre el contenedor Linux**, separadas del total de regresión: cookies `Secure`, `HttpOnly`, `SameSite=Strict`; CSRF sin token → 403; Administrative sin Usuarios/anulaciones → 403; cambio de contraseña compartida → 403; intentos Administrator de cambiar correo/rol/estado/reset del visitante → 403; logout de un visitante no revoca otro; cuatro reportes, dashboard y catálogos → 200; rutas SPA servidas por el mismo origen. El límite público produjo **429** mediante entradas inválidas que no crean registros, mientras las lecturas siguieron disponibles.

La configuración fuera de demostración y el bloqueo de cuenta por intentos erróneos se comprueban en la suite de integración. No se modificaron las políticas comerciales. Las claves Data Protection Linux quedaron fuera de `wwwroot`, directorio 0700 y archivo 0600 propiedad de `app`. El almacenamiento Free sigue siendo efímero y no dispone de cifrado DPAPI Windows: la pérdida de claves puede invalidar sesiones/tokens, sin perder registros SQL. No se promete persistencia de sesión en Render Free.

## Regresión y revisión de archivos

| Comprobación | Resultado final |
| --- | --- |
| Unitarias backend | 82 aprobadas |
| Integración con SQL Server real | 112 aprobadas, bases temporales aisladas |
| Total backend | **194 aprobadas** |
| Frontend | **157 aprobadas**, 17 archivos |
| Total regresión | **351 aprobadas, 0 fallidas, 0 omitidas** |
| Compilación Release | 0 advertencias, 0 errores |
| TypeScript / oxlint / Vite | Correctos |
| EF: cambios pendientes de modelo | Ninguno |
| `npm audit --omit=dev` | 0 vulnerabilidades informadas al ejecutar la consulta |
| `git diff --check` | Correcto |

Los TRX se conservan en `.local/test-results/prompt29/`. La imagen ejecutada corresponde al código revisado; los cambios posteriores del cierre son documentación y evidencias. No se cambiaron backend de negocio, esquema, migraciones ni dependencias para hacer pasar la validación. Se revisaron el diff, nuevos archivos, exclusiones Docker/Git y capturas para evitar publicación de secretos o artefactos. El material de prueba permanece en `.local`, fuera del contexto Docker.

## Estado de Git y preparación externa

Rama de trabajo: `feature/render-deployment`, basada en `424a0a237fe0eb0167b9eaf1f8b9efb8ec7eed81`. `main`, `dev` y el commit de `v1.0.0` permanecen intactos. El Prompt 29 autoriza commits y publicación exclusivamente de esta rama, sin integración.

La implementación, documentación y siete capturas se publicaron en el commit **`9446392242af0773002f68aac82f3b1703c61e10`**, `feat: prepare secure academic deployment for Render`, con seguimiento de `origin/feature/render-deployment`. Esta actualización documental de cierre se conserva como un commit posterior, sin reescribir el publicado. [Rama en GitHub](https://github.com/Marit-dev/Surenos-Tours-Management/tree/feature/render-deployment). La punta final se consulta con `git rev-parse HEAD`; el hash final y la sincronización se informan al terminar la publicación.

No se creó pull request ni se integró en dev/main. No se modificó la etiqueta estable. Los cambios versionables de esta fase quedan confirmados; el único directorio ajeno a la entrega que permanece sin seguimiento es el de diagramas preexistentes, según se detalla a continuación.

Los **23 archivos previamente sin seguimiento** en `docs/database/diagrams/` se preservan y se excluyen explícitamente del staging; no forman parte de esta entrega. Por ello el estado final puede mostrar ese directorio sin seguimiento aunque no haya cambios pendientes de la fase.

Permanecen pendientes únicamente las comprobaciones externas: elegibilidad/costo cero, servidor SQL y firewall Azure, OAuth GitHub, Web Service Free de Render, IP/CIDR de ingress real, variables privadas, TLS administrado, consumo/CPU en Render, acceso desde navegador externo y persistencia tras suspensión/redeploy. No se ha creado ni facturado infraestructura. No hay URL/captura externa que presentar todavía. Los pasos exactos y nombres reales de variables están en [render-free.md](render-free.md).

<details>
<summary>Registro histórico del Prompt 28 — 11 de diciembre, anterior a este cierre</summary>

## Preparación inicial del Prompt 28

Fecha: 11 de diciembre de 2026. Estado: **preparación local realizada, pendiente de revisión visual y validación del despliegue externo**. No existe todavía una URL pública comprobada. No se han creado recursos externos, contratado servicios, publicado commits ni integrado ramas.

## Git y alcance

Se inspeccionaron y actualizaron las referencias remotas antes de crear `feature/render-deployment` desde dev. `main`, `dev`, `origin/main`, `origin/dev` y el commit de `v1.0.0` apuntan a `424a0a237fe0eb0167b9eaf1f8b9efb8ec7eed81`; no se asumió que el cierre anterior estuviese ejecutado. La etiqueta estable ya existe. Esta rama conserva ese HEAD y contiene los cambios de preparación **sin commit**. El árbol tiene cambios intencionales; no se presenta como limpio. `docs/database/diagrams/` ya estaba sin seguimiento y se conserva sin editar.

No se modificaron Domain, entidades, DbContext, configuraciones del modelo, snapshot, migraciones, contratos financieros ni dependencias de paquetes. No se tocó la base de desarrollo, la base de presentación existente ni sus contraseñas. No se integró nada en main/dev ni se usó force push.

## Implementación

- Acceso académico opt-in mediante `Demo:Enabled` **y** `Demo:PublicAccessEnabled`. La demostración local anterior solo activa el primer interruptor y no divulga sus credenciales.
- `GET /api/public/access` devuelve exclusivamente la credencial pública configurada de una cuenta sintética activa con rol único Administrative. Nunca devuelve la de Administrator, SQL, bootstrap ni Data Protection. Usa las cabeceras no-store de la API.
- Login conserva marca, formulario y autenticación reales; añade tarjeta de demostración, copia y autorrelleno explícitos. No introduce autologin ni bypass de CSRF. Los enlaces oficiales se configuran y validan por proveedor/HTTPS; al no existir perfiles confirmados en el repositorio se ocultan.
- Se protege la cuenta compartida contra cambio de contraseña, correo, nombre, estado, roles y reset incluso desde la administración web. No acumula lockouts por errores y su logout no revoca otras sesiones compartidas. La política normal de las demás cuentas se conserva.
- Se mantienen permisos financieros, transacciones, auditoría y concurrencia existentes. Límites adicionales solo en modo académico: 600 solicitudes API/minuto para visitantes; cuenta pública 20 escrituras/minuto y 120/hora; operador exento. No son cuotas durables y se reinician con el proceso.
- Docker multietapa Node 24.19.0 / SDK .NET 10.0.400 / ASP.NET 10.0.16, runtime Linux no root, mismo origen, `PORT` dinámico, heap administrado de 256 MiB. `.dockerignore` excluye secretos, certificados y artefactos; `.gitattributes` garantiza LF para shell.
- Confianza explícita de proxy por IP o CIDR, sin redes universales. Health `/health` accesible en el salto interno HTTP sin abrir SQL; las rutas de aplicación conservan la redirección HTTPS. El hostname automático Render restringe AllowedHosts.
- Comando `DemoEnvironment prepare-cloud --authorize-demo`: solo base Azure SQL nueva/vacía con nombre sintético, cifrado con certificado validado y cuenta privada sintética nueva. Usa las migraciones y bootstrap oficiales; no hace reset ni importación local.
- El generador API existente admite exclusivamente el origen Render confirmado con autorización explícita y una fecha de presentación configurable. Conserva identificación efectiva de base/instancia, reclamación durable de carga única y todas las reglas de negocio. La restauración se documenta como regeneración autorizada en otra base nueva, preservando la anterior.

## Comprobaciones ejecutadas

| Comprobación | Resultado real |
| --- | --- |
| Backend Release | Correcto, 0 advertencias, 0 errores |
| Pruebas unitarias | 82 aprobadas, 0 omitidas |
| Integración con SQL Server Express real | 112 aprobadas, 0 omitidas, bases temporales aisladas |
| Total backend | **194 aprobadas** |
| Frontend | **157 aprobadas**, 17 archivos |
| Total | **351 aprobadas**, sin omisiones |
| TypeScript, oxlint y Vite build | Correctos |
| EF `has-pending-model-changes` | Sin cambios pendientes |
| Herramienta DemoEnvironment Release | Compilación correcta en salida separada, sin apphost |
| Generador Python | Sintaxis correcta y ejecución real por HTTPS |
| `git diff --check` | Correcto |
| Revisión de archivos versionables | 386 archivos examinados; sin rutas de certificados privados, dependencias ni artefactos; las coincidencias heurísticas corresponden a configuración/código de contraseñas y ejemplos, no a secretos nuevos |

Los resultados finales backend están en `.local/test-results/render-final/` (ignorados). Se añadieron cuatro pruebas de integración/configuración del acceso académico, una de proxy y cuatro frontend. Cubren ocultación fuera del modo, exclusión de Administrator, filtrado de contactos, no-store, login real, CSRF, ambos roles, contraseña protegida, protección administrativa, no lockout, logout concurrente, límites de escritura, copia/autorrelleno y fallos de configuración pública. La prueba del proxy verifica que las cabeceras de una dirección no autorizada no elevan HTTP a HTTPS.

La prueba nueva del proxy inicialmente detectó lectura prematura de configuración en el host de pruebas; se corrigió mediante resolución diferida de opciones y se repitió satisfactoriamente. Una ejecución auxiliar de DemoEnvironment encontró el apphost bloqueado porque el suministrador de secretos de prueba sigue en memoria; se compiló correctamente en una carpeta nueva con `UseAppHost=false`, sin detener el suministrador ni modificar sus secretos. No quedan errores de compilación/pruebas finales.

## Demostración aislada y persistencia

Se creó exclusivamente para esta validación `SurenosTours_Demo_e72822461ac943dcae0ee0376b58242a`, con dos cuentas sintéticas nuevas y contraseñas aleatorias mantenidas en memoria mediante el mecanismo CurrentUserOnly existente. La credencial privada no se imprime ni se versiona. Metadata/publicación de prueba bajo `.local/academic-preview/`, ignorada.

Se cargaron por API 30 clientes, 8 conductores, 10 vehículos, 90 servicios, 8 categorías, 61 ingresos, 73 gastos, 70 cuentas por cobrar y 20 por pagar. Son registros ficticios; no describen la empresa. Se contrastaron los estados y saldos DOP/USD con las respuestas reales. Después de reiniciar únicamente esta vista previa con el artefacto final se ejecutó `--verify-only`: mismas cantidades y resultados financieros, sin nuevas escrituras.

La vista previa responde en `https://localhost:7444`; `/health/ready` responde 200 y el endpoint público ofrece la cuenta Administrative de esta base. Se verificó HTTPS mediante el almacén de confianza normal de Windows, sin callbacks que acepten certificados inválidos: SHA-1 `9834561AF1A7F52EE562B0F38C4024C1FE6EB6C2`. La demostración original `https://localhost:7443/health` continúa respondiendo 200 y su proceso no se reinició.

No usar la misma sesión normal del navegador simultáneamente entre ambos puertos para comprobar autenticación: las cookies de localhost no se aíslan por puerto. La validación visual de la vista previa debe hacerse en una ventana privada o perfil independiente, conservando la sesión de presentación.

## Limitaciones y bloqueos pendientes

1. **Docker**: el cliente está instalado, pero `docker build` no puede conectar a `dockerDesktopLinuxEngine` porque no existe el pipe del motor. Se intentó iniciar Docker Desktop sin obtener un motor utilizable. No se ha construido/probado la imagen Linux ni medido su memoria bajo 512 MB. No se afirma que las etiquetas remotas de las imágenes se hayan descargado correctamente. Detener ante OOM en lugar de reducir controles de seguridad.
2. **Navegador**: se intentó usar Edge real. La herramienta detectó intervención del usuario y la ventana minimizada, sin lograr navegación/observación fiable de la nueva vista previa. Quedan pendientes revisión visual desktop/móvil del bloque nuevo, copiar/autorrellenar en navegador y navegación autenticada real de esta versión. Los tests automatizados cubren esos componentes y la API, pero no sustituyen esta revisión. No se modificaron preferencias de seguridad ni se atravesaron advertencias HTTPS.
3. **Azure/Render**: no hay recursos creados, cuentas de nube suministradas ni URL pública. Falta verificar la elegibilidad Free, firewall real, ingress confiable, SQL Azure, contenedor/memoria, despliegue, sesión independiente y persistencia externa. No se deben presentar capturas locales como publicadas.
4. **Proxy de Render**: la IP/CIDR de ingress debe obtenerse y confirmarse para el servicio real. Los rangos Outbound usados para el firewall SQL no sirven como lista de proxy confiable. No hay un valor inventado predeterminado ni confianza global.
5. **Persistencia**: Azure SQL conserva registros; el disco efímero Free pierde claves Data Protection y puede cerrar sesiones después de redeploy/suspensión. No se agrega almacenamiento de pago para evitarlo. Los visitantes comparten datos sintéticos; las cuotas en memoria no garantizan aislamiento o protección absoluta ante abuso.
6. **Costo cero**: sujeto a selección Free, elegibilidad y controles de sobreconsumo explicados en la guía. No es un compromiso de gratuidad ilimitada ni disponibilidad continua.

## Archivos afectados y siguiente paso

Infraestructura de demo: `.dockerignore`, `.gitattributes`, `Dockerfile`, `scripts/start-render.sh`; documentación: `docs/deployment/{README.md,render-free.md,render.env.example,render-preparation-report.md}`.

API/seguridad: `Program.cs`, `Hosting/{ProductionHosting.cs,PublicAccessEndpoints.cs}`, `Security/ApiSecurityConfiguration.cs`; Infrastructure: `DependencyInjection.cs`, `Identity/{AcademicDemoAccess.cs,IdentitySecurityService.cs}`; pruebas: `AuthenticationTestFactory.cs`, `AcademicDemoTests.cs`, `ReverseProxyTests.cs`.

Frontend: `pages/{LoginPage.tsx,LoginPublicAccess.tsx,LoginPublicAccess.test.tsx}`, `services/api.ts`, `index.css`. Generación: `database/tools/DemoEnvironment/{Program.cs,CloudPreparation.cs}` y `database/tools/Phase07Evidence/seed_synthetic_data.py`.

Revisar este diff y completar los pendientes locales antes de autorizar publicación/integración. Los pasos de portales, variables privadas, validación externa y entrega para Capítulo V están en [render-free.md](render-free.md). No hay nuevo hash de commit que comunicar todavía.

</details>
