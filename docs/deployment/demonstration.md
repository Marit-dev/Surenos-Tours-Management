# Demostración independiente — 11 de diciembre de 2026

La publicación se ejecuta con Production y HTTPS en `https://localhost:7443`. Solo usa una base nueva `SurenosTours_Demo_<GUID>`. No es la base que utilizará posteriormente la empresa. Clientes, conductores, vehículos, usuarios y movimientos son sintéticos; los nombres incluyen Demostración/Demo y los correos pertenecen a example.test.

## Preparación reproducible

La base actual ya está cargada: **no volver a ejecutar create ni el generador de escritura** para iniciar la presentación. No borrar `.local/demo/environment.json`, la carpeta de claves ni la base. El procedimiento siguiente de creación corresponde exclusivamente a un entorno nuevo.

```powershell
# Desde la raíz; no sobrescribe un manifiesto ni reutiliza una base existente.
dotnet run --project database/tools/DemoEnvironment -c Release -- create --authorize-demo
pwsh -File scripts/Publish-Application.ps1 -OutputPath .local/publicacion-demo -SelfContained -IncludeMigrationBundle
pwsh -File scripts/Start-Demo.ps1 -PublishPath .local/publicacion-demo
```

El primer comando solicita la contraseña del administrador con entrada oculta, crea un nombre GUID, aplica solo migraciones existentes e invoca el bootstrap oficial. Usa autenticación integrada a SQL Express local; `SURENOS_DEMO_SERVER` permite indicar otra instancia autorizada con esa misma autenticación. El manifiesto ignorado `.local/demo/environment.json` contiene únicamente servidor, nombre de base, instancia GUID y origen, nunca contraseñas. El comando `inspect` del mismo proyecto consulta exclusivamente el nombre validado del manifiesto y muestra conteos y estado del modelo.

La sesión de preparación automatizada puede usar `--ephemeral-secrets`: genera contraseñas fuertes aleatorias, solo en memoria, y ofrece un canal Windows CurrentUserOnly cuyo identificador se informa sin valores secretos. Esas contraseñas desaparecen al terminar el proceso: suministrarlas de forma privada al presentador o utilizar el modo interactivo con contraseñas elegidas por él. No escribirlas en logs, archivos, argumentos ni este documento. La página de suministro temporal de esta sesión escucha solo en localhost:5087; no debe exponerse en la red ni formar parte del despliegue.

Para la verificación local HTTPS se usa el certificado de desarrollo de ASP.NET Core confiado explícitamente por el usuario. Para acceso público es obligatorio un certificado del dominio, nunca el de localhost. El generador valida TLS; `--ca-file` permite proporcionar un certificado/CA PEM de confianza si Python no usa el almacén Windows. No existe opción para omitir la validación TLS.

## Carga mediante la herramienta existente

```powershell
$demoMetadata = Get-Content .local/demo/environment.json -Raw | ConvertFrom-Json
python database/tools/Phase07Evidence/seed_synthetic_data.py `
  ($demoMetadata.origin + '/api') --profile presentation --authorize-demo `
  --database $demoMetadata.database --instance $demoMetadata.instance
```

Solicita el correo y contraseña de `admin.demo@example.test` por entrada interactiva oculta y después la contraseña de `personal.demo@example.test`, que se crea mediante la API de Usuarios con rol Administrative. El administrador se llama Administrador de demostración; el personal, Personal de demostración. Ambos deben usar contraseñas fuertes conforme a las reglas existentes. No hay valores predeterminados.

Se amplió `seed_synthetic_data.py`; no hay un segundo generador de negocio. El perfil evidence anterior permanece disponible para su flujo original. Presentation exige HTTPS loopback, autorización explícita, prefijo de base y GUID de instancia. Tras autenticarse contrasta la identidad devuelta por `/api/demo/identity`, cuyo nombre se obtiene de SQL `DB_NAME()`, con la instancia/base esperadas. Esta capacidad solo existe si el operador habilita Demo y solo permite Administrator. La API empresarial no debe habilitarla.

Antes de escribir se registra una marca duradera de carga en la auditoría existente, dentro de una transacción serializable con `SurenosTours.Operations`; se comprueba que no haya datos de negocio ni una marca anterior. La segunda ejecución devuelve 409, incluso desde otro proceso o tras un fallo parcial. No se elimina ni modifica un conjunto preexistente. No se reintentan escrituras con resultado incierto. Tras un fallo, verificar por lectura y diagnosticar; para una nueva carga usar otra base nueva y otro manifiesto explícitamente preparado, sin borrar la anterior automáticamente.

## Conjunto y coherencia

- 30 clientes, 8 conductores, 10 vehículos de capacidades 4–50 y 8 categorías.
- 90 servicios: 50 completados con programación pasada, 15 confirmados futuros, 10 pendientes futuros, 5 en proceso y 10 cancelados. Incluye ida y vuelta y rutas de Punta Cana, Bávaro, Cap Cana, Bayahíbe, La Romana, Miches y Santo Domingo.
- 15 ingresos independientes; los cobros se registran una sola vez mediante cuentas generadas al confirmar. 60 gastos operativos, algunos asociados a servicios, más los pagos de cuentas. Tres gastos y un ingreso independiente quedan anulados.
- 70 cuentas por cobrar y 20 por pagar, con saldos pendientes, parciales, completos, vencidos y futuros. Monedas separadas y sin sobrepagos.
- Dinero distribuido entre septiembre y diciembre de 2026. Nueve servicios pendientes son de enero de 2027: hay 90 servicios totales pero 81 en el intervalo septiembre–diciembre, diferencia intencional entre conjunto total y período.

Toda la carga pasa por API, cookies, CSRF, validaciones, rowVersion y auditoría existentes. No se insertan cuentas por cobrar manualmente ni se alteran reglas para fechas históricas. Las fechas programadas y OccurredAt son históricas donde el contrato lo permite; CreatedAt, auditoría y ejecución de transiciones reflejan el momento real de preparación, sin backdating ni escrituras SQL directas de negocio.

Verificación repetible, exclusivamente lectura de negocio:

```powershell
python database/tools/Phase07Evidence/seed_synthetic_data.py `
  ($demoMetadata.origin + '/api') --profile presentation --authorize-demo --verify-only `
  --database $demoMetadata.database --instance $demoMetadata.instance
dotnet run --project database/tools/DemoEnvironment -c Release -- inspect
```

La verificación compara sumas decimales de movimientos vigentes, cuentas y reportes con el dashboard, cuenta estados y verifica totales entre páginas. No basta con que el script termine de insertar.

## Guion de presentación

Entrar como Administrator, mostrar dashboard del mes y después septiembre–diciembre; alternar DOP/USD y explicar que flujo neto no es utilidad contable. Consultar servicios completados y próximos, una cuenta parcialmente cobrada, un gasto anulado y una obligación vencida. Mostrar reportes y filtros/paginación. Cerrar sesión e ingresar como Administrative para comprobar acceso operativo y ausencia de administración de usuarios/anulaciones. Las escrituras manuales posteriores a la carga cambian legítimamente los indicadores: volver a verificar, sin intentar ejecutar el seed otra vez.

La base se conserva para la presentación. No se conecta públicamente ni se reutiliza como base empresarial. Al terminar, cerrar el suministrador de credenciales; respaldar o retirar el entorno mediante una operación explícita del administrador, nunca eliminar otras bases ni restablecer usuarios de desarrollo.

## Iniciar y detener la demostración existente

Desde PowerShell en la raíz del repositorio, con SQL Express iniciado y el certificado localhost confiable:

```powershell
Set-Location 'C:\Users\lruiz\Desktop\Surenos-Tours-Management'
pwsh -NoProfile -File .\scripts\Start-Demo.ps1 -PublishPath .local/production-publish-final
```

Abrir `https://localhost:7443/iniciar-sesion` en Microsoft Edge. No ejecutar Vite, migraciones, bootstrap ni carga de datos. El script lee el manifiesto conservado y la misma base persistente; no crea cuentas ni restablece contraseñas. Usar las credenciales de demostración ya suministradas, nunca publicarlas.

Para detener el proceso iniciado en esa terminal, pulsar **Ctrl+C**. Para detener específicamente la instancia que quedó iniciada por Codex, desde otra terminal:

```powershell
Set-Location 'C:\Users\lruiz\Desktop\Surenos-Tours-Management'
$demoExecutable = (Resolve-Path '.local/production-publish-final/SurenosTours.Api.exe').Path
$demoProcesses = @(Get-CimInstance Win32_Process -Filter "Name='SurenosTours.Api.exe'" |
    Where-Object { $_.ExecutablePath -eq $demoExecutable })
foreach ($demoProcess in $demoProcesses) {
    Stop-Process -Id $demoProcess.ProcessId -ErrorAction Stop
}
```

El filtro compara la ruta absoluta del ejecutable y no detiene otros procesos dotnet, SQL Server o aplicaciones ajenas. Después, iniciar con el comando anterior. No borrar la base para liberar el puerto. La aplicación se dejó ejecutándose al finalizar el cierre.

Comprobación de disponibilidad y datos existentes, sin modificarlos:

```powershell
Invoke-RestMethod https://localhost:7443/health/ready
dotnet run --project database/tools/DemoEnvironment -c Release -- inspect
```

El cierre verificó un reinicio conservando todos los conteos, las dos cuentas activas, sus PasswordHash y SecurityStamp (comparados mediante huella local, sin imprimirlos) y el certificado confiable. Si se renueva el certificado de desarrollo, reiniciar solo la aplicación y actualizar el PEM público usado por las pruebas; no exportar la clave privada ni omitir las advertencias del navegador.
