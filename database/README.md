# Base de datos

Fase 02: SQL Server con EF Core 10.0.15 y ApplicationDbContext integrado con Identity. El modelo tiene 11 tablas de dominio y 7 de Identity; EF agrega __EFMigrationsHistory al migrar.

## Artefactos para revisión

- Migración: backend/src/SurenosTours.Infrastructure/Persistence/Migrations/20261202112711_InitialDomainModel.cs, con Designer y ApplicationDbContextModelSnapshot.
- Script: database/scripts/InitialDomainModel.sql, generado por EF desde 0 hasta InitialDomainModel, sin USE ni credenciales.
- Documentación: docs/database/data-dictionary.md, entity-relationship.md, business-rules.md y pending-decisions.md.
- Generador de diccionario y diagrama: database/tools/ModelDocumentation, fuera de la solución de aplicación y sin paquetes adicionales.

El script debe revisarse antes de aplicarse. No es idempotente ni debe ejecutarse de nuevo sobre tablas existentes. No se ejecuta automáticamente al arrancar la API.

## Configuración segura de desarrollo

Desde la raíz, en PowerShell:

~~~powershell
dotnet tool restore
dotnet restore SurenosTours.sln

# Sustituir por el servidor y una base NUEVA aprobados para desarrollo.
# El ejemplo no contiene credenciales, usa autenticación integrada de Windows.
$env:ConnectionStrings__DefaultConnection = 'Server=.\SQLEXPRESS;Database=SurenosTours_Development;Integrated Security=True;Encrypt=True;TrustServerCertificate=True'
~~~

Alternativamente:

~~~powershell
dotnet user-secrets set 'ConnectionStrings:DefaultConnection' 'Server=.\SQLEXPRESS;Database=SurenosTours_Development;Integrated Security=True;Encrypt=True;TrustServerCertificate=True' --project backend/src/SurenosTours.Infrastructure
~~~

Api e Infrastructure comparten UserSecretsId SurenosTours-Development. La factory de diseño lee User Secrets y después variables de entorno; la variable prevalece. Api usa sus proveedores estándar de ASP.NET Core. Nunca copiar conexiones reales en archivos versionados. ASP.NET Core no carga .env automáticamente. TrustServerCertificate=True se limita al desarrollo local.

## Reproducir artefactos sin conectarse

~~~powershell
dotnet ef migrations script 0 InitialDomainModel --project backend/src/SurenosTours.Infrastructure --context ApplicationDbContext --output database/scripts/InitialDomainModel.sql
dotnet ef migrations has-pending-model-changes --project backend/src/SurenosTours.Infrastructure --context ApplicationDbContext
dotnet run --project database/tools/ModelDocumentation -- docs/database
~~~

La generación de scripts y los metadatos no abren una conexión. La factory requiere una cadena con estructura válida aunque no se vaya a conectar. **No ejecutar migrations add InitialDomainModel otra vez:** la migración inicial ya está en el repositorio. Para futuros cambios se revisará el modelo antes de generar otra migración.

## SQL Server local y aplicación de migraciones

Se identificó la instancia local .\SQLEXPRESS como SQL Server Express 2022, versión 16.0.1000.6. Conexión integrada de Windows comprobada. Esta fase **no creó ni modificó una base de la aplicación**; las únicas migraciones ejecutadas fueron en bases temporales nuevas de pruebas.

Si otro entorno no dispone de instancia: instalar SQL Server 2022 Express/Developer con Database Engine, habilitar autenticación integrada, confirmar nombre de instancia y acceso local, y configurar una base nueva de desarrollo. Verificar servidor/versión con una consulta de solo lectura antes de usar herramientas EF. No apuntar a producción ni a bases existentes desconocidas. No se incluye un comando de aplicación automática de migraciones.

## Pruebas SQL Server reales con aislamiento

~~~powershell
# Opt-in explícito; Database=master es obligatorio como conexión administrativa.
$env:SURENOS_TEST_SQLSERVER = 'Server=.\SQLEXPRESS;Database=master;Integrated Security=True;Encrypt=True;TrustServerCertificate=True;Connect Timeout=10'
dotnet test SurenosTours.sln
Remove-Item Env:SURENOS_TEST_SQLSERVER
~~~

La fixture crea SurenosTours_Phase02Tests_<GUID> desde cero, aplica la migración y elimina **solo esa base creada por la fixture** al finalizar. La conexión debe apuntar explícitamente a master y tener permiso para crear/eliminar bases. No se reutilizan ni vacían bases existentes; CREATE falla si el nombre ya existe. Una terminación forzada del proceso puede impedir la limpieza; inspeccionar manualmente cualquier base con ese prefijo antes de borrarla.

Sin SURENOS_TEST_SQLSERVER, las 11 pruebas SQL se omiten explícitamente; no se sustituyen por InMemory. Las pruebas de dominio, metadatos y API sí se ejecutan sin servidor. No configurar la variable globalmente o en producción.

Nunca guardar respaldos, archivos de datos ni secretos en Git.
