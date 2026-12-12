# Despliegue vigente: Render Starter + MonsterASP.NET SQL Server

Prompt 31, 12 de diciembre de 2026. Esta estrategia reemplaza Azure/Render Free e IIS para la demostración. El usuario contrata **Starter (US$7/mes base)** desde el portal; no se autorizan discos, bases Render ni servicios adicionales. La denominación actual puede aparecer como `0.5c-512mb` (Starter): comprobar el resumen antes de contratar. [Planes Render](https://render.com/docs/compute-plans).

## Configuración exacta del servicio

1. Render → **New → Web Service** → conectar `Marit-dev/Surenos-Tours-Management`.
2. Rama **`feature/render-deployment`**, runtime **Docker**, raíz vacía (raíz del repositorio), Dockerfile **`./Dockerfile`**.
3. Región **Frankfurt**, una instancia, **Starter**, sin servicios adicionales ni disco. La contratación la realiza el usuario.
4. Health check **`/health`**. Conservar despliegue manual durante la preparación.
5. Configurar las variables siguientes con el archivo privado preparado localmente, nunca con secretos copiados al chat o Git.

| Variable | Valor |
| --- | --- |
| `ASPNETCORE_ENVIRONMENT` | `Production` |
| `ASPNETCORE_HTTPS_PORT` | `443` |
| `ConnectionStrings__DefaultConnection` | Servidor público `tcp:db87223.public.databaseasp.net,1433`; base/usuario `db87223`; contraseña privada; `Encrypt=True;TrustServerCertificate=False;Connect Timeout=45` |
| `Demo__Enabled` | `true` |
| `Demo__PublicAccessEnabled` | `true` |
| `Demo__PublicEmail` | Correo nuevo `@example.test` suministrado en terminal privada |
| `Demo__PublicPassword` | Contraseña pública nueva suministrada en terminal; se mostrará expresamente en login |
| `Demo__DatabaseName` | **`db87223`** |
| `Demo__InstanceId` | GUID persistido en `.local/monster-render/deployment.json` |
| `DataProtection__KeysPath` | `/tmp/surenos-keys` |
| `ReverseProxy__LogPeer` | `true` solo durante la identificación inicial del ingress |
| `ReverseProxy__KnownProxies__0` | IP **confirmada** del proxy inmediato; no inventarla ni usar una IP Outbound |

Render suministra `PORT` y `RENDER_EXTERNAL_HOSTNAME`; el script existente respeta ambos. No configurar Azure, IP interna de MonsterASP.NET, secretos `Bootstrap__*`, `VITE_*` privados ni confianza global en proxies. No se necesita PFX: Render termina HTTPS. Las claves Data Protection son efímeras; un reemplazo de instancia puede cerrar sesiones sin perder SQL. No se añade un disco de pago.

## Estado y preparación de SQL

La inspección inicial confirmó TLS con validación normal, servidor SQL 2025 versión `17.0.5065.9`, login/base `db87223`, cero tablas de usuario y permisos CREATE TABLE/ALTER. Por tanto no hay migraciones/usuarios previos del Prompt 30 que duplicar. La contraseña SQL se recibió por entrada oculta y se almacena solo bajo `.local` cifrada con DPAPI.

**Estado ejecutado en el Prompt 31:** se aplicaron una sola vez `20261202112711_InitialDomainModel` y `20261202120416_UniqueUserEmail`. La verificación posterior confirmó **19 tablas**, dos entradas correctas en `__EFMigrationsHistory`, **0 usuarios, 0 roles y 0 reclamaciones de carga**. La conexión y las capacidades transaccionales también se verificaron desde el runtime Linux con su confianza de certificados predeterminada. No se modificaron bases locales.

**No volver a ejecutar `prepare-cloud` ni las migraciones sobre esta instancia.** El paso pendiente es el bootstrap oficial `SurenosTours.Api.dll --bootstrap-admin`, con `ConnectionStrings__DefaultConnection` y `Bootstrap__DisplayName`, `Bootstrap__Email`, `Bootstrap__Password` suministrados privadamente. Ese comando crea los roles y el primer operador sin restablecer uno existente; después se retiran las variables `Bootstrap__*`. La terminal privada de cuentas debe completarse antes. El material de esta operación está protegido bajo `.local/monster-render/` y no se publica.

**Actualización tras el suministro privado:** el bootstrap oficial ya se ejecutó correctamente. Se verificaron **1 usuario, 2 roles, 1 Administrator activo y 0 cargas sintéticas**. No repetirlo. Las contraseñas privada y pública son distintas; los valores de Render quedaron preparados bajo `.local/monster-render/`, cifrados con DPAPI en los campos sensibles. La cuenta Administrative y los datos esperan la URL HTTPS real del servicio.

La herramienta admite exclusivamente esta combinación pública de MonsterASP.NET, su base y login, puerto 1433 y TLS validado; las demás bases se rechazan. Se mantienen el esquema, migraciones, negocio y guardas existentes. La autorización explícita es `--authorize-monster-db87223`.

```powershell
dotnet build database/tools/DemoEnvironment -c Release -p:UseAppHost=false -o .local/monster-render/tool
# Con ConnectionStrings__DefaultConnection suministrada privadamente:
dotnet .local/monster-render/tool/DemoEnvironment.dll inspect-cloud --authorize-monster-db87223
# Referencia para una preparación DESDE CERO autorizada; NO repetir en la instancia ya migrada:
dotnet .local/monster-render/tool/DemoEnvironment.dll prepare-cloud --authorize-demo --authorize-monster-db87223
```

`inspect-cloud` verifica identidad, TLS, `sp_getapplock` sobre `SurenosTours.Operations`, Serializable y actualización de rowversion con una tabla temporal y rollback. No crea tablas persistentes. `prepare-cloud` rechaza cualquier esquema ya existente: no vuelve a migrar, vaciar ni restablecer una base preparada. Ante interrupción, inspeccionar historial y usuarios antes de continuar. El bootstrap oficial crea únicamente el operador privado; no crea la cuenta pública.

No utilizar `TrustServerCertificate=True` aunque aparezca en la cadena inicial del panel. El proveedor documenta certificado Let's Encrypt para el hostname público y validación mediante `False`. [TLS oficial](https://help.monsterasp.net/databases/mssql/secure-connection), [cadena remota](https://help.monsterasp.net/databases/mssql/connection-string).

## Primer deploy y proxy real

Después de completar variables y preparar la base, desplegar manualmente la rama. `/health` debe responder 200. Abrir la URL HTTPS real asignada; con `ReverseProxy__LogPeer=true` se registra una sola IP de transporte inmediata al llegar una petición con cabecera reenviada, sin cookies, tokens ni credenciales. Confirmar en la topología del servicio que corresponde al ingress, añadir la IP o CIDR mínimo verificado y retirar el diagnóstico (`false`). No se confía automáticamente en lo observado.

Comprobar `/health/ready`, redirección HTTP→HTTPS, ausencia de bucles y CSRF/cookies Secure. No usar `ASPNETCORE_FORWARDEDHEADERS_ENABLED=true`, listas vacías que confíen en todos ni redes universales. Si la cadena real de cabeceras/topología no coincide con el salto simétrico configurado, revisar con evidencia del servicio antes de cambiarla.

Render → servicio → **Connect → Outbound** proporciona los rangos de salida hacia SQL. Si MonsterASP.NET permite restringirlos, autorizar todos los rangos de esa región y retirar aperturas innecesarias. Mantener Remote access habilitado. Esos rangos **no son el ingress HTTP**. [Rangos oficiales](https://render.com/docs/outbound-ip-addresses).

## Cuenta pública y datos

Una vez exista la URL HTTPS real y el operador privado esté preparado:

```powershell
$origin = Read-Host 'Origen HTTPS REAL asignado por Render, sin barra final'
$meta = Get-Content .local/monster-render/deployment.json -Raw | ConvertFrom-Json
$publicEmail = Read-Host 'Correo público configurado en Render'
python database/tools/Phase07Evidence/seed_synthetic_data.py "$origin/api" `
  --profile presentation --authorize-demo --allow-remote-demo --expected-origin $origin `
  --database db87223 --instance $meta.instance --anchor-date $meta.anchor --staff-email $publicEmail
```

El generador solicita el operador y contraseña por terminal y crea Administrative con la misma contraseña pública configurada en Render. No crear esa cuenta manualmente antes. La identidad API comprueba el destino real autorizado, base e instancia; la reclamación transaccional impide cargar dos veces o escribir sobre datos previos. Si aparece conflicto, detenerse e inspeccionar; no borrar ni reintentar a ciegas.

Verificar login, copiar/autorrellenar, dashboard, transporte, finanzas DOP/USD y cuatro reportes. Repetir con `--verify-only` después de un reinicio para comprobar persistencia, sin volver a sembrar. Generar capturas **externas reales** solamente tras validar el despliegue. Las capturas de `docs/evidence/render-local` siguen siendo locales.

## Intervención necesaria

El usuario suministra las cuentas en la terminal privada, contrata Starter y conecta el repositorio desde Render. Hace falta la URL real y la evidencia del ingress para concluir la configuración y ejecutar la carga remota. No se contrata nada automáticamente ni se modifican main, dev o v1.0.0.

Para cargar variables sin imprimir secretos: una vez suministradas las cuentas, se prepara `.local/monster-render/render-public.env` (solo valores no secretos) y los valores sensibles permanecen cifrados con DPAPI. En este equipo, `pwsh -NoProfile -File .local/monster-render/copy-render-value.ps1 -Name ConnectionStrings__DefaultConnection` copia únicamente la cadena SQL para pegarla en su variable de Render; repetir con `-Name Demo__PublicPassword` para la contraseña pública. No pegar esos valores en chat, logs ni archivos versionados. El archivo público no incluye ambos secretos ni las credenciales privadas del operador.
