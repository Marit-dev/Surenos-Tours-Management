# Demostración académica: Render Free y Azure SQL Database Free

Validación local completada el 12 de diciembre de 2026 (Prompt 29). **No se ha realizado un despliegue externo.** Utilizar la rama `feature/render-deployment`, cuya publicación se autoriza en este cierre; no integrarla en dev/main. No sustituye la demostración Windows existente ni usa su base, usuarios o contraseñas. No ejecutar los comandos de la nube contra `SurenosToursManagementDev` ni contra la base local de presentación. Consultar el [informe de cierre](render-preparation-report.md) y las [evidencias locales](../evidence/render-local/README.md).

## Arquitectura y límites de costo

Una imagen Docker Linux sirve React y ASP.NET Core 10 desde el mismo origen. Render termina TLS; Kestrel escucha el puerto interno `PORT`. No se necesitan Node, certificados PFX ni un servidor SQL dentro del contenedor en ejecución. SQL permanece en Azure SQL Database: no se cambia el motor.

Seleccionar **Web Service / Free**, una sola instancia, sin disco persistente, direcciones IP dedicadas, servicios auxiliares ni ampliaciones. El plan anuncia 0.1 CPU y 512 MB RAM ([especificaciones](https://render.com/docs/compute-plans)). La imagen usa GC de estación de trabajo y un límite de heap administrado de 256 MiB; esto **no limita toda la memoria del proceso**. Se probó la imagen Linux local con `--memory 512m --memory-swap 512m`: máximo observado por `docker stats` 162.1 MiB durante carga, autenticación, dashboard, reportes y navegación; sin OOM ni reinicios automáticos. La imagen ocupa 123.01 MiB. El reinicio controlado tardó 2.998 s hasta HTTPS y SQL listos. Son mediciones locales, sin límite de CPU aplicado, no una garantía de rendimiento en Render: repetir allí memoria, CPU, tiempos de despertar y consultas Azure SQL.

Render Free suspende tras 15 minutos sin tráfico, puede tardar aproximadamente un minuto en despertar y pierde el disco efímero. Comparte 750 horas gratuitas por workspace al mes. **Free no significa sobreconsumo ilimitado gratuito**: ancho de banda y minutos de build pueden facturarse si hay método de pago. Para este proyecto, usar una cuenta sin método de pago y límite de gasto de builds en cero cuando esté disponible; si no puede garantizarse suspensión en lugar de cobros, detener la creación. No usar monitores para mantenerlo despierto. [Límites oficiales de Render](https://render.com/docs/free).

Azure SQL Free ofrece actualmente 100 000 vCore-segundos, 32 GB de datos y 32 GB de respaldo mensuales por base, sujeto a elegibilidad. Seleccionar **pausar al agotar la cuota hasta el próximo mes**, nunca continuar con cargos. No confundir el crédito inicial de Azure con una oferta permanentemente gratuita. No activar servicios adicionales de pago. El presupuesto/alerta de Azure por sí solo **no es un límite que impida cargos**. Si el portal no muestra la oferta y costo estimado cero, detenerse. [Oferta y condiciones](https://learn.microsoft.com/en-us/azure/azure-sql/database/free-tier?view=azuresql).

## 1. Crear una base nueva — intervención del usuario en Azure

### Orden de trabajo después de publicar la rama

1. **Usuario, Azure:** entrar al hub SQL y seleccionar **Start free**; no elegir una base estándar de pago.
2. **Usuario, Azure:** configurar el servidor lógico nuevo y sus credenciales SQL privadas; crear la base vacía con el identificador sintético generado abajo.
3. **Usuario, Azure:** confirmar costo estimado cero y **pausar al agotar la cuota**, sin servicios complementarios de pago.
4. **Usuario, Azure/Render:** permitir la IP del operador y después los rangos **Outbound** de la región de Render en el firewall SQL.
5. **Terminal del usuario:** compilar la herramienta y ejecutar `prepare-cloud --authorize-demo` con conexión cifrada suministrada por entorno (apartado 3).
6. **Mismo comando:** crea el operador Administrator privado mediante el bootstrap oficial; no ejecutar un segundo bootstrap ni reutilizar contraseñas locales.
7. **Usuario, Render:** crear un **Web Service / Docker / Free**, sin disco ni complementos.
8. **Usuario, Render/GitHub:** autorizar acceso al repositorio `Marit-dev/Surenos-Tours-Management`.
9. **Usuario, Render:** seleccionar **`feature/render-deployment`**, raíz del repositorio y `Dockerfile`; dejar auto-deploy desactivado durante la preparación.
10. **Usuario, Render:** completar las variables runtime de la tabla del apartado 4 y la regla de firewall faltante. Nunca poner secretos en `VITE_*`.
11. **Usuario, Render:** confirmar la IP/CIDR real de ingress y configurar `ReverseProxy__KnownProxies__0` o `ReverseProxy__KnownNetworks__0` (apartado 5).
12. **Usuario, Render:** realizar el deploy manual; verificar la URL HTTPS real, `/health` y `/health/ready` antes de cargar datos.
13. **Terminal del usuario:** iniciar el generador del apartado 7 con el operador privado; el propio generador crea la cuenta pública **Administrative** con correo/contraseña coincidentes con Render.
14. **Misma ejecución del generador:** carga una vez los datos ficticios y comprueba identidad, saldos y duplicación. No crear la cuenta pública manualmente antes ni ejecutar el generador dos veces.
15. **Usuario y revisión técnica:** validar la URL en sesión independiente, móvil, permisos y persistencia con `--verify-only` después del reinicio; entonces obtener las capturas externas para el profesor.

Los pasos de portales y los secretos privados requieren intervención del usuario. Ninguno de ellos se ha realizado automáticamente en este cierre.

Entrar al [hub de Azure SQL](https://aka.ms/azuresqlhub), elegir **Start free**. Confirmar suscripción elegible (Students Starter no está admitida), grupo de recursos y región. Crear un servidor lógico SQL y una **base vacía**; no seleccionar datos de muestra. Crear una contraseña de servidor nueva y privada; no reutilizar la cuenta de la aplicación ni credenciales locales.

Desde PowerShell en la raíz del repositorio, generar identificadores no secretos y conservarlos en notas privadas para esta instancia:

```powershell
$database = 'SurenosTours_Demo_' + [guid]::NewGuid().ToString('N')
$instance = [guid]::NewGuid().ToString()
$database
$instance
```

Usar exactamente `$database` como nombre en Azure. Revisar el resumen de costo **0**, opción de pausa al agotar cuota, almacenamiento y respaldo gratuitos, sin extras. La intervención del usuario incluye crear los recursos y aceptar las condiciones del portal. No se han creado recursos automáticamente.

## 2. Red y firewall — Azure y Render

Permitir solamente la IP pública actual del operador para aplicar el esquema y los rangos de salida de la región del futuro servicio Render. En Render: servicio → **Connect → Outbound**; copiar **todos** los CIDR. Azure SQL acepta rangos inicio/fin: convertir cada CIDR y registrar sus límites exactos. Son compartidos por otros servicios de la región; la autenticación SQL fuerte y TLS siguen siendo obligatorios. [Obtención oficial de rangos](https://render.com/docs/outbound-ip-addresses).

No habilitar acceso desde todas las direcciones ni la casilla general de permitir todos los servicios Azure. No comprar IP dedicada. Si los rangos no están disponibles hasta crear el servicio, agregar primero la IP del operador y completar las reglas de Render antes de habilitar el acceso externo. Eliminar posteriormente la regla temporal del operador si ya no se necesita.

**Estos rangos son de salida hacia SQL; no identifican al proxy de entrada HTTP y no deben copiarse a `ReverseProxy__KnownNetworks`.**

## 3. Conexión TLS y migraciones existentes

En PowerShell 7 desde la raíz, introducir los valores mediante prompts. No escribir contraseñas como argumentos de comando ni compartirlas en el chat. No usar `Start-Transcript`, `Get-ChildItem Env:` ni `dotnet user-secrets list` durante esta operación. La contraseña SQL y la del administrador son secretos distintos.

```powershell
function Read-PrivateValue([string]$Prompt) {
    $secure = Read-Host $Prompt -AsSecureString
    [System.Net.NetworkCredential]::new('', $secure).Password
}
$server = Read-Host 'Servidor Azure SQL, nombre completo terminado en .database.windows.net'
$sqlUser = Read-Host 'Usuario SQL privado del servidor'
$sqlPassword = Read-PrivateValue 'Contraseña SQL privada'
$connection = [System.Data.SqlClient.SqlConnectionStringBuilder]::new()
$connection['Data Source'] = "tcp:$server,1433"
$connection['Initial Catalog'] = $database
$connection['User ID'] = $sqlUser
$connection['Password'] = $sqlPassword
$connection['Encrypt'] = $true
$connection['TrustServerCertificate'] = $false
$connection['Connect Timeout'] = 60
$env:ConnectionStrings__DefaultConnection = $connection.ConnectionString
$env:Bootstrap__DisplayName = Read-Host 'Nombre visible del operador sintético'
$env:Bootstrap__Email = Read-Host 'Correo PRIVADO del operador sintético, terminado en @example.test'
$env:Bootstrap__Password = Read-PrivateValue 'Contraseña fuerte y privada del operador'
$env:Demo__PublicEmail = Read-Host 'Correo PUBLICO diferente, terminado en @example.test'
dotnet build database/tools/DemoEnvironment -c Release -p:UseAppHost=false -o .local/cloud-tool
if ($LASTEXITCODE -ne 0) { throw 'No se pudo compilar la herramienta.' }
dotnet .local/cloud-tool/DemoEnvironment.dll prepare-cloud --authorize-demo
if ($LASTEXITCODE -ne 0) { throw 'Preparación detenida; revisar sin repetir escrituras a ciegas.' }
Remove-Item Env:Bootstrap__DisplayName,Env:Bootstrap__Email,Env:Bootstrap__Password
$sqlPassword = $null
```

El comando acepta únicamente Azure SQL con cifrado validado, nombre `SurenosTours_Demo_<32 hex>` y **cero tablas de usuario existentes**. Aplica las migraciones ya versionadas y el bootstrap oficial del primer Administrator. No genera migraciones, no vacía bases ni copia usuarios locales. Si hay una interrupción después de crear tablas, no repetir contra esa base ni eliminarla: inspeccionar y preparar otra base Free nueva autorizada.

Guardar la cuenta privada en un gestor personal; no mostrarla en la página ni subirla a Render como `Bootstrap__*`. Para menor privilegio en runtime, el operador puede crear un usuario SQL contenido dedicado con acceso de lectura/escritura al esquema de la aplicación, sin permisos DDL; las migraciones se aplican antes con la cuenta privada. El generador escribe exclusivamente por API. No reducir permisos del esquema de Identity a costa de romper su funcionamiento.

Azure SQL soporta `sp_getapplock`; las escrituras continúan usando `SurenosTours.Operations`, transacciones, restricciones y rowVersion. La validación real en Azure sigue pendiente: comprobar acceso SQL, bloqueo transaccional, `rowversion`, aplicación de migraciones y regresión antes de declarar publicada la demo. [Compatibilidad de sp_getapplock](https://learn.microsoft.com/en-us/sql/relational-databases/system-stored-procedures/sp-getapplock-transact-sql).

## 4. Configurar el acceso académico y el servicio Render

La cuenta pública se crea **nueva** con rol **Administrative**. No puede gestionar usuarios, anular movimientos financieros ni cambiar la cuenta compartida. Su correo y contraseña se mostrarán deliberadamente en login; nunca colocar aquí las credenciales privadas de SQL o del operador. Preparar una contraseña nueva de 12–128 caracteres con mayúscula, minúscula, número y símbolo. Es una credencial pública de una base exclusivamente sintética.

Después de la revisión y publicación autorizada del código, en Render conectar GitHub al repositorio `Marit-dev/Surenos-Tours-Management`, autorizar solamente el repositorio requerido y crear **New → Web Service → Docker → Free**. Elegir la rama revisada, raíz del repo y `Dockerfile`, una instancia, sin disco, sin otros servicios. Desactivar despliegue automático mientras se prepara la instancia. No usar main sin autorización. Estos pasos de OAuth y creación en portales los realiza el usuario.

Variables runtime reales; usar el formulario privado de Render para los secretos, no archivos completados versionados:

| Variable | Valor / propósito |
| --- | --- |
| `ASPNETCORE_ENVIRONMENT` | `Production` |
| `ASPNETCORE_HTTPS_PORT` | `443`, redirección pública segura |
| `ConnectionStrings__DefaultConnection` | Cadena Azure SQL; `Encrypt=True;TrustServerCertificate=False`; cuenta SQL dedicada si se preparó |
| `Demo__Enabled` | `true`, habilita el entorno sintético explícito |
| `Demo__PublicAccessEnabled` | `true`, habilita divulgación y protección de la cuenta pública |
| `Demo__PublicEmail` | El correo público nuevo `@example.test`, distinto del operador |
| `Demo__PublicPassword` | La contraseña pública nueva; debe coincidir con la que se usa al crear la cuenta por API |
| `Demo__DatabaseName` | `$database`, exactamente la nueva base Azure |
| `Demo__InstanceId` | `$instance`, GUID de esta instancia |
| `ReverseProxy__KnownProxies__0` | IP real verificada del proxy inmediato; ver apartado siguiente |
| `ReverseProxy__KnownNetworks__0` | Alternativa CIDR de ingress confirmado; no configurarlo vacío ni confiar en todas las redes |
| `DataProtection__KeysPath` | `/tmp/surenos-keys` (ya predeterminado en Docker) |
| `Contact__FacebookUrl`, `Contact__InstagramUrl`, `Contact__WhatsAppUrl` | Opcionales, únicamente URLs HTTPS oficiales confirmadas |

`PORT` y `RENDER_EXTERNAL_HOSTNAME` los suministra Render. El script respeta `PORT`, escucha en `0.0.0.0` y usa el hostname de Render para `AllowedHosts`. No poner credenciales en `VITE_*`: el frontend se compila con `/api`. No se hallaron enlaces sociales oficiales verificados en el repositorio, por lo que los enlaces se omiten hasta configurarlos; no hay autenticación social.

La plantilla [render.env.example](render.env.example) es solo referencia; los campos vacíos deben completarse en el portal o eliminarse si opcionales.

## 5. Proxy HTTPS — condición previa a la validación externa

Render termina TLS y envía tráfico al contenedor por HTTP interno. ASP.NET Core debe confiar **solo** en el proxy de entrada identificado. No hay una IP/CIDR de ingress del servicio aún verificada: **este dato está pendiente hasta crear el servicio**. No inventar el rango ni usar `0.0.0.0/0`, `::/0` o `ASPNETCORE_FORWARDEDHEADERS_ENABLED=true`.

Obtener la dirección inmediata o el CIDR de ingress mediante información del servicio/soporte de Render. Para diagnosticar una primera petición, se puede habilitar temporalmente `Logging__LogLevel__Microsoft.AspNetCore.HttpOverrides=Debug`: el middleware informa el proxy desconocido; confirmar que corresponde al ingress del servicio y usar el rango mínimo autorizado, contemplando sus cambios al reiniciar. Retirar ese nivel al terminar. Si el proveedor no permite identificarlo de forma fiable, **detener la apertura de la demo e informar**, no aceptar cabeceras arbitrarias.

Configurar `ReverseProxy__KnownProxies__0` (y siguientes índices si hay varios) o `ReverseProxy__KnownNetworks__0` con esa información. Se aceptan `X-Forwarded-For` y `X-Forwarded-Proto` simétricos, un salto; la topología real debe confirmarse. Las pruebas locales verifican que una dirección no autorizada no puede simular HTTPS. [Guía de proxy de ASP.NET Core](https://learn.microsoft.com/en-us/aspnet/core/host-and-deploy/proxy-load-balancer?view=aspnetcore-10.0).

Health check de Render: `/health` (liveness sin SQL, permitido en el salto HTTP interno para no redirigir el probe). `/health/ready` comprueba SQL y se usa manualmente al validar; no programarlo como sondeo continuo porque consume la cuota SQL e impide su pausa. Login, CSRF y API continúan requiriendo HTTPS correctamente reconocido, cookies `Secure`, `HttpOnly`, `SameSite=Strict` y mismo origen. Nunca desactivar validación TLS ni introducir `--insecure`.

## 6. Build y primer arranque

```powershell
docker build -t surenos-tours:academic .
# SOLO con la configuración privada nueva ya suministrada al proceso actual:
docker run --rm --name surenos-academic --memory 512m -p 10000:10000 `
  --env ConnectionStrings__DefaultConnection --env Demo__Enabled `
  --env Demo__PublicAccessEnabled --env Demo__PublicEmail --env Demo__PublicPassword `
  --env Demo__DatabaseName --env Demo__InstanceId surenos-tours:academic
# En otra terminal: comprobar consumo sin mostrar variables privadas.
docker stats --no-stream surenos-academic
```

El contenedor usa usuario `app`, no root, puerto >=1024 y tres etapas: Node build, .NET publish y runtime ASP.NET. No aplica migraciones, crea cuentas ni siembra datos al arrancar. `.dockerignore` excluye `.local`, secretos, certificados, bases y artefactos. El ejemplo Docker comprueba arranque/memoria local; para probar autenticación completa necesita un proxy HTTPS de prueba con la confianza explícita anterior. No abrir el contenedor directamente por HTTP para el profesor.

La imagen Linux se construyó y ejecutó satisfactoriamente con sus etiquetas oficiales, sin cambiar dependencias. La validación usó una base SQL Server 2022 nueva en una red Docker local, SQL con `Encrypt=True;TrustServerCertificate=False`, una CA local confiada únicamente por los contenedores y un proxy HTTPS con el certificado localhost ya confiable de Windows. No copiar a Render los certificados, secretos, IP de proxy, identificadores ni configuración de este arnés `.local`. En Azure SQL se utiliza su cadena pública válida; no se necesita la CA de prueba.

En Render, ejecutar el primer despliegue manual cuando rama, Free, variables y firewall estén revisados. Usar la URL HTTPS asignada **real**, nunca una URL inventada. Antes de sembrar, `/health/ready` debe responder 200 y `/api/public/access` no debe divulgar credenciales hasta que exista la cuenta Administrative activa. No subir PFX/PEM privados: Render administra el certificado público.

## 7. Cargar los datos ficticios por la API

Usar Python 3 y el generador existente. Conservar la fecha elegida para verificaciones posteriores. El generador solicita por terminal la cuenta privada nueva del operador y su contraseña (entrada oculta), después la contraseña pública al crear Administrative; esta última debe ser idéntica a `Demo__PublicPassword` de Render. No usar la cuenta local ni sus contraseñas.

```powershell
$origin = Read-Host 'Origen REAL HTTPS asignado, sin /api ni barra final'
$anchor = Get-Date -Format 'yyyy-MM-dd'
python database/tools/Phase07Evidence/seed_synthetic_data.py "$origin/api" `
  --profile presentation --authorize-demo --allow-remote-demo --expected-origin $origin `
  --database $database --instance $instance --anchor-date $anchor --staff-email $env:Demo__PublicEmail
if ($LASTEXITCODE -ne 0) { throw 'Carga detenida. No repetir sin inspeccionar el estado.' }
```

Solo se admite el origen HTTPS `*.onrender.com` confirmado, base con prefijo y GUID, y coincidencia con la identidad efectiva del servidor. La reclamación atómica `DemoSeedClaimed` impide repetir la carga incluso tras una ejecución parcial. Todos los registros pasan por los contratos, permisos, CSRF y reglas financieras reales. No se importan usuarios, hashes ni bases locales. El perfil produce 30 clientes, 8 conductores, 10 vehículos, 90 servicios, 8 categorías y obligaciones/movimientos en DOP y USD. Las fechas de la presentación se desplazan con `$anchor`; no falsificar el reloj de la aplicación.

Al finalizar, limpiar variables privadas de la terminal (sin imprimirlas):

```powershell
Remove-Item Env:ConnectionStrings__DefaultConnection -ErrorAction SilentlyContinue
$connection.Clear(); $connection=$null; $sqlUser=$null
```

Mantener la conexión runtime exclusivamente en Render. No mantener `Bootstrap__*` en Render ni en el shell. Desactivar `Demo__Enabled` quitaría además los endpoints de preparación; para esta demo debe conservarse habilitado, pero la reclamación persistida bloquea una segunda carga y exige Administrator.

## 8. Validación externa y persistencia

En navegador normal y sesión independiente: abrir HTTPS sin advertencias, confirmar credenciales públicas sintéticas, copiar/autorrellenar (no iniciar automáticamente), entrar, restaurar sesión y salir. Administrative accede a dashboard, catálogos, servicios, finanzas y reportes; no a usuarios ni anulaciones Administrator. Verificar rechazo de cambios de contraseña/estado/rol/correo de la cuenta compartida, CSRF ausente, doble envío y rowVersion desactualizado. El operador privado conserva su acceso Administrator para la defensa.

La cuenta compartida no acumula bloqueos por contraseña errónea; sigue vigente el límite por IP de 10 intentos/minuto. Solo en este modo se añaden 600 solicitudes API/minuto para visitantes y 20 escrituras/minuto + 120/hora para la cuenta compartida (contadores en memoria por instancia, no una cuota durable). El operador está exento de esos límites de demo para cargar los datos. Un visitante no revoca las sesiones de los demás al salir. Las operaciones públicas modifican datos ficticios compartidos; los límites reducen abuso, no aíslan cada visitante ni sustituyen controles del proveedor.

Confirmar desktop y móvil, rutas SPA al recargar `/servicios`, `/ingresos` y `/reportes/servicios`, monedas separadas y fechas America/Santo_Domingo. Reiniciar el servicio Render y ejecutar:

```powershell
python database/tools/Phase07Evidence/seed_synthetic_data.py "$origin/api" `
  --profile presentation --authorize-demo --allow-remote-demo --expected-origin $origin `
  --database $database --instance $instance --anchor-date $anchor `
  --staff-email $env:Demo__PublicEmail --verify-only
```

Este comando verifica, no vuelve a sembrar. Antes/después, contrastar cantidades y finanzas sin escrituras de visitantes durante la comparación. Los registros están en Azure SQL y persisten independientemente de Render. Las claves Data Protection están en disco efímero: reiniciar/redeploy/suspensión puede invalidar cookies, CSRF y tokens; se debe iniciar sesión de nuevo, **sin perder datos ni cambiar contraseñas**. No se promete persistencia de sesiones con el plan Free. Un almacenamiento externo protegido de claves sería otra arquitectura/recurso y queda fuera del costo cero aprobado.

## 9. Restauración autorizada de la demostración

No hay reset público ni proceso destructivo automático. Con autorización explícita del responsable, crear **otra base vacía Free nueva**, aplicar este procedimiento, crear cuentas sintéticas nuevas y cargar una vez; verificarla y cambiar las variables de Render a la nueva instancia mediante despliegue manual. Conservar la base anterior y sus credenciales hasta decidir su retiro en una tarea separada. No borrar registros ni ejecutar el generador sobre la base anterior.

La oferta Free no admite convertir/restaurar una base existente como nueva Free; no asumir que una restauración BACPAC/PITR mantiene gratuidad. Usar la regeneración reproducible sintética y revisar el cupo de nuevas bases. [Limitaciones de la oferta](https://learn.microsoft.com/en-us/azure/azure-sql/database/free-offer-faq?view=azuresql).

## 10. Entrega para el Capítulo V

Solo después de desplegar y validar externamente: registrar URL real, credenciales **públicas** de prueba, captura real de login y dashboard publicado, acceso desde sesión independiente, fecha, proveedor y límites. No presentar las capturas de localhost como evidencia externa. Nunca incluir la contraseña del operador, SQL, cookies ni configuración del portal en las capturas.

Pendientes de intervención del usuario en los portales: crear exclusivamente los recursos gratuitos de Azure/Render, autorizar GitHub para el repositorio y seleccionar `feature/render-deployment`; suministrar privadamente los secretos nuevos; confirmar el proxy ingress y firewall; validar el consumo y acceso externos. La publicación de la rama está autorizada por el Prompt 29; la integración en dev/main y el despliegue de recursos externos no se realizan en este cierre. No se altera v1.0.0 ni la demostración local original.
