# Evidencias de Fase 07

**Estado: PENDIENTE.** Todavía no hay capturas reales. Las revisiones visuales que se hicieron durante el desarrollo usaron un servidor simulado y no cuentan como evidencia, por eso no se incluyen.

Las capturas se toman con un navegador real sobre la aplicación completa (API y React) conectada a una base SQL Server **temporal y exclusiva** para evidencias, que se elimina al terminar. No se usa la base permanente de desarrollo. Los datos son sintéticos: los clientes llevan el apellido "Prueba" y los acreedores terminan en "de prueba". Las imágenes no deben mostrar contraseñas, cookies ni tokens.

## Generar los datos sintéticos

El script `database/tools/Phase07Evidence/seed_synthetic_data.py` usa solo la API, con sesión y CSRF, así que pasa por todas las reglas de negocio. No contiene credenciales: pide el correo y la contraseña del administrador de evidencias al ejecutarse. Si la base ya tiene servicios, se detiene. Solo necesita Python 3, sin paquetes adicionales.

En PowerShell, desde la raíz del repositorio. Ajusta `Server=` a la instancia local; el nombre de la base debe ser nuevo:

~~~powershell
$env:ConnectionStrings__DefaultConnection = 'Server=.\SQLEXPRESS;Database=SurenosTours_Phase07Evidence;Integrated Security=True;Encrypt=True;TrustServerCertificate=True'
dotnet ef database update --project backend/src/SurenosTours.Infrastructure --context ApplicationDbContext
dotnet run --project backend/src/SurenosTours.Api --launch-profile http -- --initialize-security
# Bootstrap del administrador de evidencias con correo @example.test (ver docs/security/authorization.md)
dotnet run --project backend/src/SurenosTours.Api --launch-profile http
~~~

En otra terminal, con la API corriendo:

~~~powershell
python database/tools/Phase07Evidence/seed_synthetic_data.py http://localhost:5080/api
npm --prefix frontend run dev
~~~

Carga 10 servicios del mes actual (completados, en proceso, confirmados, pendientes y un cancelado; incluye viajes de ida y vuelta), cobros parciales y totales, gastos en cuatro categorías (uno anulado), un ingreso independiente y tres cuentas por pagar (una vencida, una en USD). Al terminar, cierra la API y elimina la base `SurenosTours_Phase07Evidence`. En Linux los comandos son los mismos con `export` y la autenticación `User Id=sa` del contenedor.

## Capturas previstas

| Archivo | Contenido |
| --- | --- |
| 01-dashboard.png | Dashboard completo del mes actual |
| 02-dashboard-dop.png | Bloque financiero, gráficos y actividad en DOP |
| 03-dashboard-usd.png | Los mismos bloques en USD (`/inicio?moneda=2`) |
| 04-reporte-servicios.png | Reporte de servicios con totales por moneda |
| 05-reporte-flujo-efectivo.png | Flujo de efectivo en DOP con detalle de movimientos |
| 06-reporte-cuentas-por-cobrar.png | Cuentas por cobrar con saldos derivados y vencidas |
| 07-reporte-cuentas-por-pagar.png | Cuentas por pagar con abonos parciales |
| 08-dashboard-movil.png | Dashboard en vista móvil (390 px) |
