# Evidencias reales — Fase 07

Capturas del 6 de diciembre de 2026, en navegador real, con React y API conectados a SQL Server. Solo datos sintéticos; no representan operaciones reales de LOS SUREÑOS TOURS. El apellido «Prueba», placas PRB, referencias y acreedores de prueba identifican el conjunto. No se capturaron contraseñas, cookies ni tokens.

## Entorno y verificación

Base exclusiva `SurenosTours_Phase07Evidence_<GUID de 32 caracteres>`, nueva, con las migraciones existentes. API loopback 5086 y Vite 5186, separados de desarrollo 5080/5173. Se comprobó la conexión explícita al iniciar la API, usando la misma metadata de creación de la base. Dos cuentas temporales con contraseñas aleatorias en memoria; acceso manual del usuario para Administrator y Administrative. Ninguna credencial del propietario fue utilizada.

Antes de cargar se verificó el dashboard vacío. El script revisado `database/tools/Phase07Evidence/seed_synthetic_data.py` utilizó únicamente endpoints autorizados y CSRF; las cookies permanecieron en memoria. Se reforzó para exigir URL loopback explícita, puerto exclusivo y nombre único de base con prefijo/GUID; rechaza el destino habitual de desarrollo. Estas guardas no descubren por sí mismas la base utilizada por la API: es obligatorio verificar primero la conexión efectiva y la propiedad del proceso/puerto. No basta con comprobar que no existen servicios.

Invocación, una vez creada la base nueva, aplicadas las migraciones existentes, inicializados roles y administrador sintético mediante el bootstrap oficial y arrancada una API exclusiva con su conexión explícita:

```powershell
# Sustituir por el nombre único realmente creado y verificado; nunca una base permanente.
$qaDatabaseName = 'SurenosTours_Phase07Evidence_<GUID de 32 caracteres>'
python database/tools/Phase07Evidence/seed_synthetic_data.py http://localhost:5086/api --database $qaDatabaseName
```

El nombre de ejemplo debe sustituirse; el script lo rechazará mientras conserve los marcadores. El correo y la contraseña se suministran de forma interactiva, con entrada oculta para la contraseña. No guardar credenciales en scripts, Git ni argumentos de línea de comandos. No reutilizar una base existente. Tras revisar las evidencias, detener los procesos propios y eliminar exclusivamente la base generada tras validar su nombre y propiedad.

Carga comprobada: 10 servicios (3 completados, 1 en proceso, 3 confirmados, 2 pendientes y 1 cancelado), 7 cuentas por cobrar, 3 por pagar, 6 ingresos y 10 gastos, uno anulado. Los cobros y pagos son movimientos únicos. La comprobación SQL final encontró cero cuentas por cobrar duplicadas.

| Moneda | Ingresos | Gastos vigentes | Flujo neto | Por cobrar actual | Por pagar actual |
| --- | --- | --- | --- | --- | --- |
| DOP | 20,000.00 | 12,200.00 | 7,800.00 | 17,500.00 | 21,000.00 |
| USD | 380.00 | 160.00 | 220.00 | 250.00 | 200.00 |

Vencido: DOP 10,500 por cobrar y 6,000 por pagar; USD cero. Se compararon los cuatro reportes mediante HTTP real entre páginas de un elemento, verificando totalCount y totales constantes. Cada cuenta vigente coincidió con los cinco campos monetarios/de estado de su ficha financiera. Los reportes se revisaron además en el navegador con ambos roles.

## Capturas

| Archivo | Contenido |
| --- | --- |
| [00-dashboard-vacio.jpg](00-dashboard-vacio.jpg) | Base vacía: ceros y estados vacíos |
| [01-dashboard-completo.jpg](01-dashboard-completo.jpg) | Dashboard completo, operación, DOP, gráficos y actividad |
| [02-dashboard-dop.jpg](02-dashboard-dop.jpg) | Vista de escritorio del dashboard DOP |
| [03-dashboard-usd.jpg](03-dashboard-usd.jpg) | Dashboard completo con USD separado |
| [04-reporte-servicios.jpg](04-reporte-servicios.jpg) | Servicios, estados y totales por moneda |
| [05-reporte-flujo-efectivo.jpg](05-reporte-flujo-efectivo.jpg) | Entradas y salidas vigentes, flujo neto y detalle |
| [06-reporte-cuentas-cobrar.jpg](06-reporte-cuentas-cobrar.jpg) | Saldos derivados, cobros y vencimientos |
| [07-reporte-cuentas-pagar.jpg](07-reporte-cuentas-pagar.jpg) | Obligaciones, pagos y saldos |
| [08-dashboard-movil.jpg](08-dashboard-movil.jpg) | Dashboard completo en viewport 390 × 844 |
| [09-dashboard-administrative.jpg](09-dashboard-administrative.jpg) | Mismos indicadores con Personal administrativo |

JPEG originales del navegador; las capturas completas incluyen contenido con desplazamiento vertical. Escritorio 1440 × 1000; móvil con ancho útil 375 y scrollWidth 375, sin desbordamiento horizontal del documento. Las tablas anchas tienen desplazamiento interno. Se conservan logo original, menú blanco, fondo crema, tipografía y paleta aprobados. No son mockups ni respuestas simuladas.

Ambas sesiones se cerraron. Se detuvieron los cuatro procesos propios y se eliminó exclusivamente la base temporal creada para esta actividad. La metadata quedó ausente y los puertos 5086, 5087 y 5186 sin listener. No se tocaron servidores ni datos de desarrollo. Las limitaciones de exportación, cliente y lectura concurrente constan en el [informe](../../reporting/phase-07-report.md).
