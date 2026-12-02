# Autenticación y seguridad de sesión

## Implementación

ASP.NET Core Identity conserva usuarios y hashes en ApplicationDbContext. Application define DTOs/contratos independientes del framework; Infrastructure implementa Identity y la validación de cookies; Api publica Minimal APIs. Domain no cambia ni depende de Identity.

No hay registro público, JWT, tokens de sesión en JSON, almacenamiento en localStorage, login externo ni interfaces React. Inicio de sesión por Email, único mediante Identity y mediante índice SQL filtrado de NormalizedEmail. Las cuentas nuevas reciben un único rol soportado.

## Cookies y expiración

| Aspecto | Implementado |
|---|---|
| Cookie de sesión | SurenosTours.Session en Development; __Host-SurenosTours.Session fuera de Development |
| Cookie CSRF | SurenosTours.Csrf en Development; __Host-SurenosTours.Csrf fuera de Development |
| HttpOnly | Ambas cookies; JavaScript no lee sus valores |
| Secure | Always fuera de Development; SameAsRequest solo en desarrollo local |
| SameSite | Strict |
| Alcance | Path=/, sin Domain; host actual |
| Duración | Sesión no persistente en navegador y ticket absoluto de 30 minutos, sin renovación deslizante |
| Cache | Respuestas /api con Cache-Control: no-store y Pragma: no-cache |
| Redirecciones | API devuelve 401/403 con ProblemDetails; no redirecciones HTML al login |

Cookie Authentication protege el ticket mediante ASP.NET Core Data Protection, con ApplicationName SurenosToursManagement. En Windows las claves usan el almacén del perfil y sus protecciones predeterminadas. No se versionan claves. Un despliegue con varias instancias necesitará persistencia compartida y protección de claves explícitas; esa infraestructura no se ha desplegado en esta fase.

## CSRF

1. Solicitar GET /api/auth/csrf. El backend emite cookie CSRF HttpOnly y devuelve el **token de solicitud** y headerName X-CSRF-TOKEN en JSON.
2. Enviar la cookie y el token de solicitud mediante el encabezado X-CSRF-TOKEN en cada POST/PUT/PATCH/DELETE del grupo /api.
3. Login y logout también están protegidos. No basta con la cookie; se valida con IAntiforgery.ValidateRequestAsync.
4. Después de login, logout o cambio de identidad, obtener un token nuevo. El token anterior está asociado a la identidad previa y no sirve para la nueva.
5. Mantener el token de solicitud solo en memoria del frontend. No es una credencial de sesión y no reemplaza la cookie HttpOnly.
6. Un token ausente, inválido, de otra cookie o de otra identidad produce 403 sin ejecutar la mutación.

El filtro CSRF del grupo actual protege todos sus métodos que modifican estado. Los futuros grupos /api deberán reutilizar protección CSRF y RequireAuthorization, no crear rutas fuera de ese convenio sin revisión.

SameSite no sustituye CSRF. No se habilita CORS: el acceso normal es del mismo origen.

## Contraseñas, intentos y revocación

- Identity exige longitud mínima 12, al menos 4 caracteres distintos, mayúscula, minúscula, dígito y símbolo. DTOs limitan longitud máxima a 128.
- Contraseñas se procesan con el hasher de Identity. No se guardan ni registran en texto plano; los DTOs de entrada son clases que no generan un ToString con sus campos.
- Cinco intentos fallidos bloquean la cuenta por 15 minutos. La transición al bloqueo cambia SecurityStamp y registra UserLockedOut, revocando tickets anteriores aun cuando termine el bloqueo.
- Login admite como máximo 10 solicitudes por minuto por IP, sin cola; exceso devuelve 429. El contador del limitador es local a cada proceso.
- Correo inexistente, contraseña incorrecta, cuenta inactiva y cuenta bloqueada producen el mismo código/mensaje 401. traceId puede variar; no identifica si el correo existe. Para cuentas desconocidas/inactivas se ejecuta una verificación de hash con un valor aleatorio no utilizable; no se garantiza igualdad exacta de tiempos.
- SessionCookieEvents consulta IsActive, SecurityStamp y bloqueo en cada solicitud autenticada. No hay intervalo ni caché de validación que mantenga privilegios anteriores.
- Desactivar/reactivar, modificar datos de perfil, cambiar rol, cambiar contraseña o restablecerla administrativamente cambia SecurityStamp.
- Logout invalida **todas** las sesiones del usuario, además de eliminar la cookie de ese navegador.
- Cambio de contraseña exige la actual y cierra todas las sesiones, incluida la solicitante; se requiere nuevo login.
- Una revocación se observa en la siguiente solicitud. No cancela operaciones que ya superaron autorización y están en ejecución. Las mutaciones administrativas revalidan el rol y el estado del actor dentro de su transacción.
- MFA no se implementa; si una cuenta tiene TwoFactorEnabled por un cambio externo, este login la rechaza en vez de saltarse ese requisito.

## Restablecimiento administrativo

POST /api/users/{id}/reset-password solo permite Administrator autenticado con CSRF. Recibe una contraseña nueva que debe cumplir la política, genera un token de restablecimiento de Identity en memoria y lo consume inmediatamente; el token no se devuelve, registra ni persiste. El proveedor de tokens tiene duración configurada de 15 minutos. Se revocan todas las sesiones y se registra UserPasswordReset en la misma transacción.

No hay recuperación pública ni envío de correo. La entrega al titular de la contraseña elegida y su cambio posterior requieren un canal seguro externo. No se implementó una obligación automática de cambiarla en el siguiente acceso. Nunca enviar contraseñas mediante tickets, chats o documentos del repositorio.

## HTTPS y orígenes

Producción: React y /api deben servirse con el mismo esquema HTTPS, host y puerto. HSTS y redirección HTTPS se activan fuera de Development. Terminar HTTPS directamente en el servidor o configurar, durante el despliegue, encabezados reenviados **solo de proxies confiables**; no se habilitó confianza universal en X-Forwarded-*.

Desarrollo:

~~~powershell
dotnet run --project backend/src/SurenosTours.Api --launch-profile http
npm --prefix frontend run dev
~~~

Abrir http://localhost:5173. Vite reenvía /api a http://localhost:5080. Usar rutas relativas y conservar localhost de forma consistente. No mezclar 127.0.0.1 con localhost. La excepción de cookies no Secure existe solo en Development para el proxy local HTTP.

Perfil HTTPS opcional:

~~~powershell
dotnet dev-certs https --trust
dotnet run --project backend/src/SurenosTours.Api --launch-profile https
~~~

Escucha en https://localhost:7080 y en el puerto HTTP local 5080. Confiar en el certificado es un paso manual del desarrollador. No se instaló confianza de certificados automáticamente.

Referencias oficiales consultadas: [Identity](https://learn.microsoft.com/en-us/aspnet/core/security/authentication/identity-configuration?view=aspnetcore-10.0), [antiforgery](https://learn.microsoft.com/aspnet/core/security/anti-request-forgery?view=aspnetcore-10.0).
