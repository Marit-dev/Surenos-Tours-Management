# Autorización y gestión de usuarios

## Roles y políticas

| Política reutilizable | Administrator | Administrative | Alcance |
|---|---|---|---|
| ManageUsers | Sí | No | Endpoints /api/users implementados |
| ReadAudit | Sí | No | Reservada para futura consulta de auditorías |
| VoidFinancialMovements | Sí | No | Reservada para futuras anulaciones financieras |
| ManageAdministration | Sí | Sí | Futuros clientes, conductores y vehículos |
| ManageOperations | Sí | Sí | Futuros servicios y trayectos |
| RecordFinancialMovements | Sí | Sí | Futuros ingresos, gastos, cobros y pagos |
| ReadReports | Sí | Sí | Futuros reportes |

Las políticas exigen usuario autenticado y rol; no hay autorización basada solo en UI. No se han implementado módulos financieros, operativos, reportes ni un endpoint de consulta de auditorías. La existencia de una política no equivale a que exista ese módulo.

Los endpoints privados actuales están en un grupo /api con RequireAuthorization; login y csrf son excepciones anónimas explícitas. /api/users agrega ManageUsers. Health y OpenAPI de Development siguen disponibles para la verificación técnica; OpenAPI no se publica en Production.

## Gestión implementada

Administrator puede listar usuarios paginados (máximo 100 por página), consultar por ID, crear con un rol soportado, actualizar Email/DisplayName, cambiar rol, activar/desactivar y restablecer contraseña. Email se usa también como UserName. No se devuelven PasswordHash, SecurityStamp, datos de bloqueo, cookies ni tokens de restablecimiento.

No existe operación de eliminación de usuarios. La desactivación preserva FK históricas y auditoría. No se aceptan roles arbitrarios ni propiedades de Identity por asignación masiva desde JSON. IsActive no forma parte del DTO de creación: las cuentas creadas por el administrador están activas.

## Último administrador activo y concurrencia

Las operaciones de seguridad usan una transacción SQL y sp_getapplock con recurso fijo SurenosTours.Security.UserAdministration, modo Exclusive, dueño Transaction y espera máxima de 10 segundos. El bloqueo se comparte entre procesos de la aplicación que utilizan esa base.

Dentro de la transacción:

1. Se descartan entidades cargadas antes del bloqueo y se reconsulta el estado.
2. Se comprueba que el actor continúa activo y con rol Administrator para mutaciones administrativas.
3. Antes de desactivar o degradar un Administrator activo, se cuentan los administradores activos con rol efectivo en SQL.
4. Si quedaría menos de uno, se responde 409 last_administrator y se revierte.
5. Los cambios de Identity, SecurityStamp y AuditLog se confirman juntos.

También se serializan altas, perfiles, contraseñas, login/contadores y bootstrap para evitar carreras entre estos flujos. Es una solución acotada para una aplicación privada de pocos usuarios; no se incorporaron servicios distribuidos ni tablas de bloqueo.

Las pruebas ejecutan desactivación y degradación concurrentes desde dos administradores y verifican que permanezca uno activo. IsActive determina el conteo; un bloqueo temporal de login no equivale a desactivación. El acceso SQL directo queda fuera de esta garantía y debe restringirse mediante permisos operativos.

## Auditoría

Se registran eventos con EntityType ApplicationUser, ID del usuario afectado, actor y descripción fija sin valores sensibles:

- AdministratorBootstrapped (actor NULL, operación explícita de consola).
- UserCreated.
- UserUpdated.
- UserActivated / UserDeactivated.
- UserRoleChanged.
- UserPasswordReset.
- UserPasswordChanged.
- UserSignedOut.
- UserLockedOut (actor NULL, evento de seguridad).

Los intentos fallidos rechazados no generan eventos de gestión salvo la transición al bloqueo. Login satisfactorio tampoco genera un AuditLog nuevo. No se registran correo, contraseña, hash, cookie, token o payload de la petición en Description. Las protecciones append-only de la Fase 02 siguen vigentes.

## Inicialización y primer administrador

Los roles no se insertan automáticamente durante el arranque HTTP. Comando explícito e idempotente:

~~~powershell
dotnet run --project backend/src/SurenosTours.Api --launch-profile http -- --initialize-security
~~~

Bootstrap explícito:

~~~powershell
$bootstrapSecret = Read-Host 'Contraseña inicial (mínimo 12, mayúscula/minúscula/dígito/símbolo)' -AsSecureString
try {
  $env:Bootstrap__Email = Read-Host 'Correo del propietario'
  $env:Bootstrap__DisplayName = Read-Host 'Nombre visible'
  $env:Bootstrap__Password = [System.Net.NetworkCredential]::new('', $bootstrapSecret).Password
  dotnet run --project backend/src/SurenosTours.Api --launch-profile http -- --bootstrap-admin
}
finally {
  Remove-Item Env:Bootstrap__Email,Env:Bootstrap__DisplayName,Env:Bootstrap__Password -ErrorAction SilentlyContinue
  $bootstrapSecret.Dispose()
}
~~~

No pegar contraseñas como argumentos literales ni guardarlas en archivos versionados. El ejemplo usa entrada oculta y variables temporales del proceso; el secreto existe necesariamente en memoria mientras Identity lo procesa. También se puede usar configuración externa protegida, nunca valores predeterminados.

El bootstrap inicializa roles y crea un administrador únicamente si no hay ninguna membresía Administrator. Si ya existe un administrador, incluso inactivo, no crea otro ni cambia ninguna contraseña. Si el correo suministrado ya pertenece a otra cuenta, falla; no la promueve silenciosamente. Ambos comandos terminan sin abrir el servidor HTTP y no aplican migraciones.

La base permanente quedó con los roles y **sin usuarios** porque no se suministraron credenciales de propietario. Se verificó el bootstrap en bases temporales con contraseñas aleatorias de pruebas. El paso manual del propietario sigue pendiente y no bloquea las verificaciones técnicas.
