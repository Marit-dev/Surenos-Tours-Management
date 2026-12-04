# Evidencias de catálogos — Fase 04C

Capturas reales de la aplicación implementada, obtenidas el 4 de diciembre de 2026 mediante navegador integrado con API y SQL Server temporal. Preparadas para el apartado 4.3 del Capítulo IV. No son maquetas.

Los nombres «Prueba», teléfonos 000, correos example.test, licencias TEST y placas TEST identifican exclusivamente registros sintéticos. Los conteos corresponden a esa base de pruebas y no describen información real de LOS SUREÑOS TOURS. No se utilizan datos personales ni credenciales del administrador permanente. No se capturan páginas de suministro de contraseñas.

| Archivo | Descripción |
| --- | --- |
| 01-clientes-listado.jpg | Catálogo de clientes de prueba, escritorio |
| 02-clientes-registro.jpg | Formulario de registro con datos de ejemplo, sin errores |
| 03-clientes-ficha.jpg | Ficha del cliente creado realmente desde React |
| 04-conductores-listado.jpg | Catálogo de conductores de prueba |
| 05-conductores-registro.jpg | Registro del conductor creado desde React |
| 06-vehiculos-listado.jpg | Listado de vehículos de prueba (ventana visible) |
| 07-vehiculos-registro.jpg | Formulario con datos de ejemplo, sin enviar ese segundo vehículo |
| 08-vehiculos-capacidad-invalida.jpg | Validación de capacidad cero |
| 09-vehiculos-placa-duplicada.jpg | Respuesta real 409 y conservación del formulario |
| 10-clientes-filtro-servidor.jpg | Búsqueda global y estado inactivo con total filtrado |
| 11-clientes-operaciones-abiertas.jpg | Conflicto real al intentar desactivar un cliente con servicio pendiente |
| 12-clientes-movil.jpg | Listado de clientes en móvil |
| 13-conductores-movil.jpg | Listado de conductores en móvil |
| 14-vehiculos-movil.jpg | Listado de vehículos en móvil |
| 15-clientes-formulario-movil.jpg | Formulario adaptable de cliente |
| 16-navegacion-administrative.jpg | Menú del rol Administrative con catálogos y sin Usuarios |
| 17-usuarios-acceso-restringido.jpg | Denegación de la ruta de usuarios al personal administrativo |
| 18-conductores-formulario-movil.jpg | Formulario adaptable de conductor |
| 19-vehiculos-formulario-movil.jpg | Formulario adaptable de vehículo |

Ventanas de prueba: escritorio 1440 × 1000, tamaño habitual del navegador integrado para las capturas 16/17 y móvil 390 × 844. Las capturas completas pueden tener mayor altura; las tablas mantienen desplazamiento interno. Se comprobó que el ancho de documento de los tres listados y de los tres formularios móviles no supera 390 px.

Se verificaron escrituras reales desde formularios React para los tres recursos con Administrator y Administrative: creación, edición, recarga, desactivación y reactivación. Con Administrator también se comprobaron búsqueda desde segunda página, filtros, conteos y rechazo por operaciones abiertas en los tres catálogos. Con Administrative se confirmó además la actualización del filtro de vehículos tras reactivar y la restricción de Usuarios. El informe de fase conserva el alcance exacto de cada comprobación.

[Integración](../../frontend/catalogs-integration.md) · [Informe](../../frontend/phase-04c-report.md).
