# Alojamiento externo previsto

Evaluación de preparación, sin contratación ni despliegue. El artefacto comprobado actualmente es Windows x64: `.local/production-publish-final/`. Mantiene React y API en el mismo origen. El navegador solo utiliza HTTPS y el acceso a SQL permanece restringido al servicio.

## Estrategia y capacidad inicial

Para reutilizar directamente el artefacto y reducir cambios, la opción preparada es Windows + IIS/ASP.NET Core Module + SQL Server persistente. Azure App Service en Windows con Azure SQL es la alternativa administrada que evita mantener un servidor SQL propio. La elección y su costo requieren autorización posterior.

Estimaciones de partida para pocos usuarios concurrentes, **no resultados de una prueba de carga ni requisitos mínimos garantizados**:

| Componente | Capacidad inicial orientativa |
| --- | --- |
| Aplicación con SQL separado | 2 vCPU, 4 GB RAM, 10 GB para publicaciones, claves y logs limitados |
| VM Windows con aplicación y SQL Express local | 4 vCPU, 8 GB RAM y 60–80 GB SSD entre SO, aplicación y datos |
| SQL separado | 2 vCPU y 4–8 GB RAM como punto inicial; dimensionar con medición |
| Datos de demo / crecimiento inicial | Reservar 5–10 GB para datos y log; respaldos cifrados en almacenamiento separado con retención definida |

Revisar consumo de memoria de SQL, concurrencia, tamaño y duración de reportes, latencia y crecimiento antes del uso empresarial. SQL Express sirve para esta demostración; comprobar los límites y licencia de la edición instalada antes de elegirlo para producción. No usar Developer para uso productivo sujeto a licencia comercial. No se requiere GPU ni Node/npm en ejecución si se entrega el paquete compilado.

## Compatibilidad por plataforma

| Plataforma | Compatibilidad y trabajo pendiente |
| --- | --- |
| Windows/IIS | Ruta preparada: ejecutable autónomo win-x64, `web.config`, Hosting Bundle/ANCM actualizado, pool y permisos de carpeta, binding HTTPS del dominio y SQL persistente. Falta validar en el servidor elegido. |
| Azure App Service | Compatible con ASP.NET Core y mismo origen. Preferir Windows de 64 bits para reutilizar el paquete actual; configurar plataforma, despliegue del paquete, HTTPS, AllowedHosts, secretos y almacenamiento persistente de claves. La alternativa Linux exige publicar para Linux o crear una imagen compatible; no subir el ejecutable win-x64 allí. |
| Azure SQL Database | Compatible en principio con el proveedor EF SQL Server usado. Suministrar `ConnectionStrings__DefaultConnection` con autenticación autorizada, `Encrypt=True` y validación de certificado; no usar autenticación integrada de SQL Express ni TrustServerCertificate. Validar las migraciones existentes, permisos, rowversion, transacciones y `sp_getapplock` en una base de ensayo del servicio antes de aprobar el despliegue. No se hizo esa prueba externa. |
| Render | Posible mediante Docker Linux y SQL Server/Azure SQL externo; el paquete Windows actual no sirve directamente. No hay Dockerfile preparado ni SQL Server administrado configurado. Se requieren imagen/runtimes Linux, puerto de la plataforma, almacenamiento persistente de Data Protection, protección de claves y configuración de proxy comprobada. No elegir Postgres ni otro motor. Es una alternativa con preparación adicional, no lista para desplegar hoy. |

Azure documenta el alojamiento conjunto de [ASP.NET Core y Azure SQL en App Service](https://learn.microsoft.com/en-us/azure/app-service/tutorial-dotnetcore-sqldb-app) y la [configuración externa de la aplicación](https://learn.microsoft.com/en-us/azure/app-service/web-sites-configure). Render admite [contenedores Docker](https://render.com/docs/docker); su sistema de archivos es efímero salvo las rutas de un [disco persistente](https://render.com/docs/disks). Estas compatibilidades de plataforma no sustituyen la validación del proyecto en el alojamiento seleccionado.

## Artefactos y configuración

Disponibles localmente, excluidos de Git: `SurenosTours.Api.exe`, DLL y runtimes .NET/ASP.NET Core 10.0.16, `wwwroot` con React compilado, appsettings públicos, `web.config` y `efbundle.exe`. No contienen la base de datos, contraseñas, claves Data Protection ni certificados privados. La [guía](README.md) explica cómo regenerar otra publicación inmutable.

Variables necesarias:

- `ASPNETCORE_ENVIRONMENT=Production`.
- `AllowedHosts`: exclusivamente los nombres del sitio autorizado.
- `ConnectionStrings__DefaultConnection`: conexión secreta de la base de destino, con TLS validado.
- `DataProtection__KeysPath`: directorio persistente protegido y fuera de wwwroot. Conservar identidad del servicio y claves al reiniciar. En Linux se necesita protección apropiada de claves en reposo; no se aplica DPAPI de Windows.
- `ReverseProxy__KnownProxies__0` y siguientes: solo si existe proxy, direcciones exactas de saltos confiables verificadas para esa topología. No usar confianza global como atajo; evaluar expresamente App Service/Render antes de exponerlos.
- `ASPNETCORE_URLS` cuando se ejecuta Kestrel directamente; el puerto y binding deben corresponder al host. El certificado de dominio se administra en IIS/plataforma o por configuración segura de Kestrel, nunca se versiona.
- `Demo__Enabled=false` para el sitio empresarial. Las tres variables `Bootstrap__DisplayName`, `Bootstrap__Email`, `Bootstrap__Password` son temporales para la primera cuenta de una base nueva y se retiran inmediatamente.

Solo en un entorno de demo privado preparado: `Demo__Enabled=true`, `Demo__DatabaseName=SurenosTours_Demo_<GUID>` y `Demo__InstanceId=<GUID>`. El script local toma estos valores del manifiesto existente; no es una plantilla para conectar la base real. El [ejemplo de entorno](production.env.example) no carga secretos automáticamente.

## Procedimiento futuro de despliegue y datos sintéticos

1. Autorizar alojamiento, región, costos, dominio, acceso a SQL, respaldos y responsables. Crear infraestructura y base nuevas; restringir administración y conexiones. No modificar la demostración local existente.
2. Generar el paquete para el sistema operativo/arquitectura elegidos; configurar secretos, HTTPS, proxy y claves persistentes. Verificar que el paquete no incluya archivos locales.
3. Para una base empresarial vacía: ejecutar el bundle de migraciones con identidad de despliegue, inicializar roles y bootstrap oficial con contraseña suministrada de forma segura. Retirar bootstrap y permisos DDL; mantener Demo deshabilitado. **No cargar datos sintéticos en esta base.**
4. Para publicar la demostración ya preparada: trabajar con una copia de respaldo verificada de **la base sintética**, nunca de desarrollo/empresa. Restaurarla a otra base nueva de demo en SQL Server; si el destino es Azure SQL Database, preparar una exportación/importación BACPAC y verificar compatibilidad antes de transferirla. Una importación con esquema no requiere aplicar nuevamente las migraciones ya registradas. Confirmar historial y modelo antes de ejecutar cualquier bundle. No borrar ni reseedear el original, no ejecutar bootstrap sobre la copia con usuarios existentes y no regenerar contraseñas.
5. Alternativamente, crear un conjunto nuevo mediante el procedimiento [reproducible de demo](demonstration.md), suministrando nuevas credenciales elegidas por el operador y usando los endpoints existentes. El generador actual exige HTTPS loopback: no admite una URL pública remota. Para usarlo contra otra instancia se requiere un canal administrativo local/túnel cuya resolución y certificado mantengan validación TLS; no relajar su guardia ni desactivar certificados. No se ha preparado un cargador remoto automático.
6. No transferir sesiones ni claves DPAPI locales a otra identidad como si fueran portables. En el nuevo host preparar claves persistentes propias y realizar login con las mismas credenciales de las cuentas importadas. Mantener la demo externa privada y limitada a participantes autorizados.
7. Verificar vida/readiness, inicio/cierre de sesión, cookies, CSRF, roles, recarga SPA, API 404/405, dashboard, cuatro reportes, saldos DOP/USD y conteos. Contrastar con el informe, probar reinicio y restauración de respaldo. Solo después autorizar el acceso previsto.

No se ejecutó ninguno de estos pasos sobre infraestructura externa durante el cierre.
