# Evidencias de transporte — Fase 05B

Capturas reales del navegador sobre una base SQL Server temporal aislada, con datos sintéticos de prueba. No describen operaciones ni importes reales de LOS SUREÑOS TOURS. Preparadas para selección e incorporación al apartado 4.3 del Capítulo IV.

No se capturan la página auxiliar de credenciales, contraseñas, cookies ni tokens. Nombres de cuentas y contactos son exclusivamente de prueba. Los GUID visibles identifican registros temporales y no son credenciales. Son capturas del viewport; en formularios largos muestran secciones, no la página completa.

| Archivo | Descripción |
| --- | --- |
| [01](01-servicios-listado.jpg) | Listado real, filtros y servicios DOP/USD |
| [02](02-registro-ida.jpg) | Nuevo servicio en modo Solo ida |
| [03](03-servicio-pendiente.jpg) | Ficha pendiente; confirmación bloqueada antes de asignar |
| [04](04-confirmacion-dialogo.jpg) | Diálogo de confirmación del borrador temporal asignado; se cerró sin ejecutar en esta captura |
| [05](05-servicio-confirmado.jpg) | Confirmado con cuenta vinculada |
| [06](06-servicio-en-proceso.jpg) | En proceso tras iniciar como Administrative; botón Completar disponible |
| [07](07-servicio-completado.jpg) | Ida completada, 1 de 1 |
| [08](08-registro-ida-vuelta.jpg) | Formulario dinámico con sección de regreso; captura sin guardar ese borrador |
| [10](10-seleccion-recursos.jpg) | Conductor y vehículo seleccionados desde disponibilidad real para cuatro pasajeros; vehículo de doce plazas |
| [12](12-conflicto-version.jpg) | 409 de versión y opciones de conservación/recarga |
| [14](14-ida-vuelta-completada.jpg) | Viaje completado, 2 de 2 |
| [15](15-filtros-y-fechas.jpg) | Búsqueda, estado, viaje, moneda y día inclusivo aplicados en servidor |
| [16](16-cancelacion-dialogo.jpg) | Diálogo de cancelación de un pendiente como Administrative, con motivo |
| [17](17-servicio-cancelado.jpg) | Cancelación persistida |
| [18](18-trayecto-historico.jpg) | Trayecto retirado conservado en historial separado |
| [19](19-listado-movil.jpg) | Listado móvil |
| [20](20-formulario-movil.jpg) | Registro móvil |
| [21](21-detalle-movil.jpg) | Ficha móvil de viaje completado |
| [22](22-permisos-administrative.jpg) | Confirmado visto por Administrative: Iniciar disponible, sin Editar ni Cancelar |
| [23](23-cancelacion-administrative.jpg) | Cancelación del pendiente persistida por Administrative; sin cuenta generada |

Inventario final: veinte imágenes JPG. Los servidores, credenciales en memoria y base temporal se retiraron después de verificar los resultados; estas rutas de registros no corresponden a la base de desarrollo.

La numeración conserva la trazabilidad de la captura; 09, 11 y 13 se descartaron porque no mostraban con claridad el resultado que se pretendía documentar. Las comprobaciones funcionales correspondientes se describen en el [informe](../../frontend/phase-05b-report.md); una imagen por sí sola no prueba una transacción ni la integridad SQL.
