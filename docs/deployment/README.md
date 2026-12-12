# Despliegue y demostración

**Estrategia vigente (Prompt 31): [Render Starter + SQL Server de MonsterASP.NET](render-monster.md).** Sustituye la alternativa Azure/Render Free para la entrega académica; no se continuará con Azure ni con IIS en MonsterASP.NET.

La preparación académica gratuita tiene su propia [guía Render Free + Azure SQL Free](render-free.md), [plantilla de entorno](render.env.example) e [informe de validación](render-preparation-report.md). El despliegue externo permanece pendiente de revisión y de los pasos manuales en los portales; no reemplaza la demostración local.

La publicación reúne React compilado y ASP.NET Core en el mismo origen HTTPS. Vite sigue separado en desarrollo. No hay CORS nuevo ni cambios de reglas, entidades o migraciones. La API no migra ni crea usuarios al arrancar normalmente.

## Alternativa de alojamiento

Para esta entrega se recomienda un servidor Windows con IIS, ASP.NET Core Module del Hosting Bundle actualizado y SQL Server persistente, en la misma máquina o en una instancia privada. SQL Express puede servir para la demostración; revisar capacidad, licencia, mantenimiento y respaldos antes de uso empresarial. La publicación autónoma Windows incluye .NET y ASP.NET Core 10.0.16; IIS sigue necesitando el módulo de hosting. No se necesita Docker para esta opción.

Infraestructura externa pendiente de proporcionar/autorizar: servidor Windows con acceso administrativo controlado, IIS/Hosting Bundle, SQL Server persistente, almacenamiento para base y respaldos, identidad del servicio, dominio/DNS y certificado HTTPS válido. No publicar SQL Server en Internet. No se han contratado servicios ni desplegado externamente.

Fuentes oficiales: [IIS y ASP.NET Core](https://learn.microsoft.com/aspnet/core/host-and-deploy/iis/?view=aspnetcore-10.0), [archivos estáticos](https://learn.microsoft.com/aspnet/core/fundamentals/static-files?view=aspnetcore-10.0), [confianza en proxies](https://learn.microsoft.com/aspnet/core/host-and-deploy/proxy-load-balancer?view=aspnetcore-10.0).

## Compilar y publicar

Desde PowerShell en la raíz, con SDK .NET 10.0.400, Node 24 y npm del proyecto:

```powershell
pwsh -File scripts/Publish-Application.ps1 -OutputPath .local/publicacion-nueva -SelfContained -IncludeMigrationBundle
```

El destino debe ser nuevo; nunca se borra ni sobrescribe una publicación anterior. El script instala las dependencias frontend del lockfile en una carpeta de compilación aislada bajo `.local`, excluyendo archivos `.env` locales. Compila React con `/api`, publica Release y copia únicamente dist a wwwroot. Tailwind descubre clases desde src, manteniendo el mismo resultado al compilar fuera de frontend. El paquete incluye `web.config`, ejecutable Windows, DLL, wwwroot, configuración pública y, con la opción indicada, `efbundle.exe` de las migraciones existentes. No contiene cadenas reales, cuentas, certificados privados, fuentes del frontend ni node_modules.

Sin `-SelfContained`, el servidor debe tener un runtime ASP.NET Core 10.0.16 o posterior compatible. No usar runtime 10.0.15 para la publicación pública. Se actualizaron los paquetes de ASP.NET Core/Identity/EF y dotnet-ef a 10.0.16 por el [aviso Microsoft CVE-2026-136581](https://github.com/dotnet/aspnetcore/security/advisories/GHSA-47j5-f64q-w7xc). La aplicación no expone passkeys, pero la distribución se prepara con el parche. No se actualiza a .NET 11 ni se cambia de motor de datos.

## Configuración del servidor

Usar variables de entorno o el almacén de secretos del alojamiento; [production.env.example](production.env.example) solo enumera nombres, no se carga automáticamente. Configurar Production, AllowedHosts con el dominio real y `ConnectionStrings__DefaultConnection` con SQL Server persistente y TLS válido (`Encrypt=True`, validación del certificado del servidor). `TrustServerCertificate=True` se reserva a SQL Express local de demostración. No usar la base de desarrollo ni User Secrets de desarrollo en el servidor.

Publicar como sitio IIS dedicado, bindings HTTPS válidos y application pool sin CLR administrado. Dar lectura a la publicación y escritura únicamente al directorio persistente DataProtection:KeysPath, con ACL de la identidad del servicio. En Windows las claves se protegen con DPAPI de esa identidad; conservarla al reiniciar y restaurar. No colocar claves en wwwroot. Guardar base de datos, claves de protección y configuración secreta en respaldos separados y protegidos.

Las cookies de Production conservan `__Host-`, Secure, HttpOnly, SameSite=Strict, Path=/ y sin Domain. CSRF sigue obligatorio en mutaciones; el token de petición permanece solo en memoria. No se habilita registro público. Las respuestas API no se cachean. Se incluyen cabeceras de contenido, framing y CSP compatibles con los gráficos existentes; no se habilita script inline.

IIS Integration configura su salto local habitual. Para otro proxy, establecer únicamente las IP exactas de los proxies inmediatos en ReverseProxy:KnownProxies. Solo se procesan X-Forwarded-For y X-Forwarded-Proto, un salto, con simetría de cabeceras. No confiar en cualquier red, no reenviar Host sin validación y no usar la variable que habilita confianza global. Probar redirecciones, host, IP de limitación y cookies con la topología real antes de exponer el sitio.

## SQL Server y primera cuenta empresarial

1. Crear una base **nueva** y persistente desde la administración SQL autorizada. No reutilizar ni restaurar datos de desarrollo/demostración en la base empresarial.
2. Preparar dos identidades: despliegue con permisos de DDL durante migraciones y aplicación con permisos de lectura/escritura requeridos por Identity, negocio y auditoría. Retirar DDL a la identidad de ejecución. Habilitar la conexión únicamente desde la aplicación.
3. Suministrar la conexión por entorno al proceso de migraciones. Ejecutar `efbundle.exe` desde la publicación, sin pasar contraseñas por argumentos. No ejecutar migraciones desde el arranque web ni crear migraciones nuevas.
4. Con la conexión y entorno Production correctos, ejecutar el mismo artefacto con `--initialize-security`.
5. Suministrar temporalmente Bootstrap:DisplayName, Bootstrap:Email y Bootstrap:Password por entorno y ejecutar `--bootstrap-admin`. Usar la entrada oculta de la terminal; nunca usar contraseñas predeterminadas ni documentarlas. El bootstrap no restablece un administrador existente.
6. Retirar las tres variables Bootstrap tras crear la cuenta; iniciar sesión manualmente y comprobar su rol. Crear Administrative mediante Usuarios con contraseña suministrada de forma segura. No dejar permisos de administración pública ni cuentas de demostración en este sitio.

Ejemplo de suministro de contraseña en PowerShell, con los valores no secretos elegidos por el operador:

```powershell
$env:Bootstrap__DisplayName = Read-Host 'Nombre visible'
$env:Bootstrap__Email = Read-Host 'Correo del primer administrador'
$secret = Read-Host 'Contraseña inicial' -AsSecureString
$pointer = [Runtime.InteropServices.Marshal]::SecureStringToBSTR($secret)
try {
  $env:Bootstrap__Password = [Runtime.InteropServices.Marshal]::PtrToStringBSTR($pointer)
  .\SurenosTours.Api.exe --bootstrap-admin
  if ($LASTEXITCODE -ne 0) { throw 'Bootstrap rechazado; revisar configuración sin imprimir secretos.' }
} finally {
  [Runtime.InteropServices.Marshal]::ZeroFreeBSTR($pointer)
  Remove-Item Env:Bootstrap__Password,Env:Bootstrap__Email,Env:Bootstrap__DisplayName -ErrorAction SilentlyContinue
  $secret.Dispose()
}
```

El administrador inicial es una operación explícita del despliegue; nunca se ejecuta automáticamente al servir HTTP.

## Comprobación posterior

- `/health`: vida del proceso, sin acceder a SQL. `/health/ready`: conectividad SQL, 200 o 503 genérico, sin revelar conexiones.
- Login y logout, restauración de sesión, cookies seguras y rechazo 403 de mutación sin CSRF.
- Recarga directa de `/inicio`, `/servicios` y `/reportes/servicios`: HTML de React; sus datos siguen protegidos por API y rutas privadas.
- `/api/no-existe` y `/api/no-existe.json`: 404 JSON, nunca index.html. Métodos no admitidos de endpoints existentes: 405. Assets inexistentes: 404.
- Con ambos roles, contrastar dashboard, reportes, monedas, saldos y autorización; comprobar móvil. OpenAPI solo se publica en Development.
- Realizar primero cualquier escritura de prueba en la base independiente de demostración, no en datos empresariales.

## Recuperación

Mantener la versión anterior inmutable. Ante error de archivos/configuración, detener el sitio y volver a apuntar a su carpeta anterior, conservando identidad y claves. Respaldar SQL antes de aplicar migraciones; ante un problema de datos, detener escrituras y restaurar un respaldo verificado a una base nueva antes de cambiar la conexión. No borrar bases, ejecutar Down ni aplicar scripts destructivos como respuesta automática. Comprobar salud, sesiones y saldos después de recuperar. Esta fase no cambia esquema, por lo que no requiere una migración de reversión.

La demostración local y su procedimiento se documentan en [demonstration.md](demonstration.md); los resultados reales y pendientes, en [readiness-report.md](readiness-report.md).

La [evaluación de alojamiento](hosting-options.md) detalla capacidad inicial orientativa, compatibilidad con Azure App Service/Azure SQL/Render, variables y el traslado previsto de una copia de datos sintéticos sin alterar la demo local.
