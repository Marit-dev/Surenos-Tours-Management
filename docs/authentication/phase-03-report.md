# Informe de Fase 03 — autenticación, autorización y usuarios

Fecha: 2 de diciembre de 2026. Rama: feature/authentication, creada desde dev tras verificar que la Fase 02 está integrada en a27208dbec9931a470d879c909d1e43ee0faa41c.

## Componentes implementados

- Application/Security: contratos de IAccountAccess, IUserAdministration e ISecurityInitializer, DTOs específicos, validación, resultados y nombres de roles/políticas. Sin dependencias de ASP.NET Core ni Identity.
- Infrastructure/Identity: servicios Identity, comandos idempotentes de inicialización, validación de cookies por solicitud, transacciones con bloqueo SQL, traducción segura de errores y verificación de hash para cuentas desconocidas.
- Api/Security: endpoints, filtro CSRF, autenticación cookie, autorización, limitador de login, respuestas ProblemDetails, manejo de excepciones y OpenAPI con esquema cookie/encabezado CSRF.
- Perfil HTTPS local opcional, proxy /api de Vite y ejemplo público VITE_API_BASE_URL=/api.
- Sin interfaces React, registro público, JWT, módulos administrativos/operativos/financieros ni despliegues. Domain y ApplicationUser conservan su estructura de Fase 02.

## Endpoints y contratos

Se implementaron 12 operaciones:

- POST /api/auth/login.
- POST /api/auth/logout.
- GET /api/auth/me.
- POST /api/auth/change-password.
- GET /api/auth/csrf.
- GET /api/users.
- GET /api/users/{id}.
- POST /api/users.
- PUT /api/users/{id}.
- PATCH /api/users/{id}/status.
- PATCH /api/users/{id}/role.
- POST /api/users/{id}/reset-password.

Contratos completos en docs/api/auth-contracts.md y OpenAPI de Development. Respuestas de usuario limitadas a Id, Email, DisplayName, IsActive y Roles. Errores con estado, título y código, sin información de excepciones ni credenciales. No hay endpoint DELETE de usuarios.

## Cookies, CSRF y revocación

Cookies HttpOnly, SameSite Strict, Path=/ y sin Domain. En producción Secure Always y prefijo __Host-. En Development Secure SameAsRequest para el proxy local HTTP. Ticket absoluto de 30 minutos, cookie no persistente y sin sliding expiration.

CSRF usa IAntiforgery, cookie HttpOnly y token de solicitud devuelto por GET /api/auth/csrf. Todas las mutaciones actuales requieren X-CSRF-TOKEN, incluidos login y logout. El token debe renovarse tras cambiar de identidad. No se guarda sesión ni contraseña en localStorage. No hay CORS abierto: React debe usar mismo origen en producción y proxy de Vite en desarrollo.

SessionCookieEvents comprueba IsActive, SecurityStamp y bloqueo contra SQL en cada solicitud autenticada. Cambios de perfil, rol, estado, contraseña y reset revocan sesiones. Logout cierra todas las sesiones del usuario. Al llegar a bloqueo por intentos también se cambia SecurityStamp, evitando que reaparezcan sesiones antiguas al terminar el bloqueo.

Identity exige contraseña de mínimo 12 caracteres y complejidad, con máximo 128 en DTOs. Cinco fallos bloquean 15 minutos; login está limitado a 10 solicitudes/minuto/IP. Los errores de correo inexistente, contraseña incorrecta, cuenta inactiva o bloqueada usan el mismo 401/código/mensaje, sin afirmar igualdad exacta de tiempos.

## Roles, autorización y último administrador

Administrator gestiona usuarios, ReadAudit y VoidFinancialMovements. Ambos roles tienen políticas para administración, operación, registro financiero y reportes. Los módulos futuros todavía no tienen endpoints: las políticas no se presentan como funcionalidades ya implementadas.

Las mutaciones administrativas revalidan al actor activo/Administrator dentro de la transacción. SQL sp_getapplock, Exclusive y Transaction, serializa las operaciones de seguridad. El conteo y la modificación del último administrador quedan en esa misma transacción. Se probaron desactivaciones y degradaciones concurrentes: una operación tiene éxito y la otra devuelve conflicto, conservando al menos uno activo.

No hay eliminación física de usuarios en la API; la desactivación mantiene referencias históricas. Los controles transaccionales aplican a los servicios implementados, no a escrituras SQL externas.

## Auditoría

Cambios de Identity, SecurityStamp y AuditLog se confirman juntos. Eventos: AdministratorBootstrapped, UserCreated, UserUpdated, UserActivated, UserDeactivated, UserRoleChanged, UserPasswordReset, UserPasswordChanged, UserSignedOut y UserLockedOut.

La descripción es fija, sin correo, contraseña, hash, cookie, token o body. No se generan eventos para cada login exitoso ni cada fallo aislado; sí al alcanzar bloqueo. Los intentos rechazados por validación/rol/CSRF no generan un cambio administrativo.

## Base permanente de desarrollo

Se comprobó previamente que **SurenosToursManagementDev no existía** en la instancia local SQL Server Express 2022 16.0.1000.6. Se creó como base nueva, permanente y exclusiva, sin sobrescribir/eliminar otra base.

La conexión integrada de Windows se guardó en User Secrets, fuera del repositorio, con el UserSecretsId compartido SurenosTours-Development. No tiene contraseña SQL. Se aplicaron exclusivamente allí:

1. 20261202112711_InitialDomainModel.
2. 20261202120416_UniqueUserEmail.

Se ejecutó el inicializador explícito de roles. Comprobación final: Administrator y Administrative presentes; **0 usuarios**. No se suministraron credenciales reales para crear al propietario.

Las pruebas utilizan bases nuevas con el prefijo de la fixture existente SurenosTours_Phase02Tests_<GUID>. Cada prueba de autenticación crea una base propia y sustituye completamente la configuración de DbContext del host HTTP. No se ejecutan contra la base permanente ni se hereda su conexión de User Secrets. Se verificó la eliminación de todas las bases de pruebas al finalizar.

## Migraciones y esquema

UniqueUserEmail agrega un índice único filtrado en NormalizedEmail. Identity exige también RequireUniqueEmail. El cambio impide duplicidad incluso al omitir la validación del servicio; existe una prueba contra SQL real.

La migración inicial y su Designer/script permanecen sin cambios. Se modificó únicamente el snapshot para reflejar el esquema nuevo y se agregó una migración con su Designer y script incremental database/scripts/UniqueUserEmail.sql. Diccionario y ER se regeneraron desde el modelo real.

EF informó **sin cambios de modelo pendientes** respecto de la última migración. La configuración de diseño mediante User Secrets también se verificó. Ningún arranque HTTP aplica migraciones, inicializa roles o crea usuarios automáticamente.

## Bootstrap seguro

- --initialize-security: crea roles si faltan; no duplica ni modifica usuarios.
- --bootstrap-admin: usa Bootstrap:Email, Bootstrap:DisplayName y Bootstrap:Password suministrados mediante configuración externa.
- La creación se realiza únicamente cuando no existe ninguna membresía Administrator. Si ya existe un administrador, incluso inactivo, no altera credenciales ni crea otro.
- No hay contraseña predeterminada ni promoción silenciosa de una cuenta existente.
- Los comandos terminan sin iniciar el servidor HTTP.
- Se probó el bootstrap repetido en SQL temporal, verificando que el hash del administrador existente no cambia.

**Pendiente de acción del propietario:** ejecutar el bootstrap con su correo, nombre y contraseña mediante entrada oculta/variables temporales, según docs/security/authorization.md. No se generaron credenciales reales ni se solicitan a través del chat.

## Compilación del backend

dotnet build SurenosTours.sln --no-restore: **correcta, 0 advertencias y 0 errores**.

## Pruebas unitarias

**32 aprobadas**, ninguna fallida ni omitida: las 23 pruebas previas de Domain y 9 casos nuevos sobre contratos, roles permitidos, validación y ausencia de campos sensibles en DTOs de respuesta.

## Pruebas de integración, HTTP y SQL Server

**55 aprobadas**, ninguna fallida ni omitida:

- 3 pruebas previas de arranque/API, ampliando OpenAPI con verificación de cookie/CSRF.
- 8 pruebas previas de metadatos y protección EF.
- 12 pruebas relacionales de persistencia: las 11 previas más unicidad SQL del correo.
- 10 casos de políticas para ambos roles y rechazo de identidad anónima.
- 22 pruebas HTTP de autenticación/usuarios, cada una con base SQL nueva.

Las pruebas cubren login, fallos genéricos, cuentas inactivas, intentos/bloqueo y limitador, logout, me, cambio/reset de contraseña, creación/edición/consulta/paginación, validación, roles, CSRF de cada mutación, tokens de otra identidad/cookie, revocación de sesiones, expiración absoluta, último administrador y concurrencia, roles/bootstrap idempotentes, auditoría, rollback de cambios conflictivos y atributos de cookies de producción.

**Total: 87 pruebas aprobadas.** Las 45 pruebas previas continúan aprobando; el número esperado de migraciones se actualizó a dos. No se utilizó InMemory. Sin opt-in SURENOS_TEST_SQLSERVER se omiten explícitamente las 34 pruebas que requieren SQL; no se omitieron en la validación final.

## Verificaciones del frontend y proxy

TypeScript, build y lint: correctos. Solo se cambió configuración de Vite, .env.example y documentación; no hay componentes, pantallas o servicios frontend nuevos.

Prueba HTTP real con API en localhost:5080 y Vite en localhost:5173:

- /api/auth/csrf mediante proxy: 200 y cookie CSRF HttpOnly/Strict.
- /api/auth/me anónimo mediante proxy: 401.
- Login sin encabezado CSRF mediante proxy: 403.
- No se imprimieron tokens/cookies ni se crearon usuarios durante la comprobación.
- Ambos servidores temporales se detuvieron después.

## Decisiones técnicas y límites

- Se reutilizó Identity, ApplicationDbContext y AuditLog. Se agregó FrameworkReference Microsoft.AspNetCore.App en Infrastructure para SignInManager/cookies/proveedores; se retiraron dos referencias explícitas de configuración ya cubiertas por ese framework. No se añadieron paquetes externos ni servicios de correo.
- El bloqueo global de seguridad favorece integridad en una aplicación privada pequeña; sería necesario revisar rendimiento/limitación distribuida si crece el uso.
- El limitador por IP es local al proceso. Un despliegue detrás de proxy requiere configurar encabezados reenviados solo para servidores confiables; no se confía indiscriminadamente en esos encabezados.
- El anillo de Data Protection usa la protección predeterminada del perfil Windows. Un despliegue deberá persistir/proteger claves, separar ambientes y coordinar instancias.
- La revocación se comprueba en la siguiente solicitud; no aborta operaciones ya autorizadas en ejecución. Las mutaciones de administración revalidan al actor dentro de la transacción.
- Reset administrativo recibe una contraseña nueva del Administrator autenticado sobre HTTPS/CSRF y usa token Identity solo en memoria. No hay entrega por correo ni cambio forzado en próximo acceso; el canal seguro de entrega es externo.
- MFA no se implementa; cuentas con TwoFactorEnabled se rechazan para no omitir ese requisito.
- Roles/políticas de módulos financieros/operativos están preparados, pero sus módulos y endpoints no se implementaron.
- No se ejecutó el bootstrap con credenciales de propietario porque no se suministraron. Esto es una acción manual pendiente, no un fallo técnico.
- No se ejecutaron pruebas de carga, auditoría externa ni despliegue productivo; no se afirman esas validaciones.

## Incidencias encontradas y resueltas

- Se ajustó la sobrecarga de escritura de ProblemDetails a la API disponible.
- La primera suite detectó que los eventos cookie instanciaban DbContext aun sin cookie/configuración en Production, generando 500 en un 404 esperado. Se cambió a resolución diferida solo al validar una sesión; regresión corregida.
- Una prueba comparaba JSON de fallos completos y fallaba por traceId distintos. Se corrigió para comparar código/mensaje y verificar que no se filtran credenciales.
- Se corrigió un carácter sobrante al ampliar las pruebas concurrentes.
- Todas las comprobaciones anteriores se repitieron y el resultado final es satisfactorio. No quedan pruebas fallidas ni verificaciones SQL omitidas.

## Estado de Git previo al cierre

Al finalizar la implementación, antes de la revisión de cierre: rama feature/authentication, HEAD a27208d y cambios sin stage, sin commits, pushes ni despliegues en esa tarea. Domain y migración inicial conservan su contenido integrado.

La configuración permanente se guardó mediante la API de User Secrets y no forma parte del diff. Artefactos bin/obj/dist, archivos de datos, secretos, certificados y archivos .env locales continúan ignorados.

## Revisión de cierre

Se revisaron autenticación, autorización, CSRF, revocación por SecurityStamp, protección transaccional del último Administrator activo y ausencia de secretos. No se detectaron hallazgos bloqueantes para el alcance implementado.

La compilación volvió a pasar sin advertencias ni errores y las 87 pruebas aprobaron, incluidas las 34 que requieren SQL Server real, sin omisiones. TypeScript, build y lint también aprobaron. EF no detectó cambios pendientes y el script incremental coincidió exactamente con el regenerado.

El diccionario, el diagrama y las reglas técnicas del modelo incorporan ahora una referencia explícita a ambas migraciones y a EmailIndex UNIQUE sobre NormalizedEmail con filtro IS NOT NULL. El generador conserva esa información al regenerar los documentos. InitialDomainModel y su script permanecen intactos. Esta revisión no crea usuarios permanentes ni utiliza contraseñas predeterminadas.

## Archivos nuevos y modificados

Inventario revisado para el commit de cierre, incluido este informe:

| Estado | Archivo |
|---|---|
| M | README.md |
| M | backend/src/SurenosTours.Api/Program.cs |
| M | backend/src/SurenosTours.Api/Properties/launchSettings.json |
| M | backend/src/SurenosTours.Application/README.md |
| M | backend/src/SurenosTours.Infrastructure/DependencyInjection.cs |
| M | backend/src/SurenosTours.Infrastructure/Persistence/Configurations/ApplicationUserConfiguration.cs |
| M | backend/src/SurenosTours.Infrastructure/Persistence/Migrations/ApplicationDbContextModelSnapshot.cs |
| M | backend/src/SurenosTours.Infrastructure/SurenosTours.Infrastructure.csproj |
| M | backend/tests/SurenosTours.IntegrationTests/ApiStartupTests.cs |
| M | backend/tests/SurenosTours.IntegrationTests/SqlServerDatabaseFixture.cs |
| M | backend/tests/SurenosTours.IntegrationTests/SqlServerPersistenceTests.cs |
| M | database/README.md |
| M | database/tools/ModelDocumentation/Program.cs |
| M | docs/README.md |
| M | docs/database/business-rules.md |
| M | docs/database/data-dictionary.md |
| M | docs/database/entity-relationship.md |
| M | frontend/.env.example |
| M | frontend/README.md |
| M | frontend/vite.config.ts |
| Nuevo | backend/src/SurenosTours.Api/Security/ApiExceptionHandler.cs |
| Nuevo | backend/src/SurenosTours.Api/Security/ApiResults.cs |
| Nuevo | backend/src/SurenosTours.Api/Security/ApiSecurityConfiguration.cs |
| Nuevo | backend/src/SurenosTours.Api/Security/CsrfFilter.cs |
| Nuevo | backend/src/SurenosTours.Api/Security/SecurityEndpoints.cs |
| Nuevo | backend/src/SurenosTours.Api/Security/SecurityOpenApi.cs |
| Nuevo | backend/src/SurenosTours.Application/Security/ISecurityServices.cs |
| Nuevo | backend/src/SurenosTours.Application/Security/SecurityContracts.cs |
| Nuevo | backend/src/SurenosTours.Application/Security/SecurityRoles.cs |
| Nuevo | backend/src/SurenosTours.Application/Security/SecurityValidation.cs |
| Nuevo | backend/src/SurenosTours.Infrastructure/Identity/IdentityResults.cs |
| Nuevo | backend/src/SurenosTours.Infrastructure/Identity/IdentitySecurityService.cs |
| Nuevo | backend/src/SurenosTours.Infrastructure/Identity/SecurityInitializer.cs |
| Nuevo | backend/src/SurenosTours.Infrastructure/Identity/SecurityTransactions.cs |
| Nuevo | backend/src/SurenosTours.Infrastructure/Identity/SessionCookieEvents.cs |
| Nuevo | backend/src/SurenosTours.Infrastructure/Identity/UnknownPasswordVerifier.cs |
| Nuevo | backend/src/SurenosTours.Infrastructure/Persistence/Migrations/20261202120416_UniqueUserEmail.Designer.cs |
| Nuevo | backend/src/SurenosTours.Infrastructure/Persistence/Migrations/20261202120416_UniqueUserEmail.cs |
| Nuevo | backend/tests/SurenosTours.IntegrationTests/AuthenticationTestFactory.cs |
| Nuevo | backend/tests/SurenosTours.IntegrationTests/AuthenticationTests.cs |
| Nuevo | backend/tests/SurenosTours.IntegrationTests/SecurityPolicyTests.cs |
| Nuevo | backend/tests/SurenosTours.UnitTests/SecurityContractTests.cs |
| Nuevo | database/scripts/UniqueUserEmail.sql |
| Nuevo | docs/api/auth-contracts.md |
| Nuevo | docs/authentication/phase-03-report.md |
| Nuevo | docs/security/authentication.md |
| Nuevo | docs/security/authorization.md |

