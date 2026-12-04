# Integración frontend de catálogos — Fase 04C

Clientes, conductores y vehículos reutilizan el sistema visual de Usuarios: menú blanco, fondo crema, paleta, tipografía, logotipo original, tablas, formularios, botones, foco y diálogos. Sin servicios de transporte, módulos financieros ni campos nuevos.

## Rutas y acceso

| Catálogo | Listado | Registro | Ficha / edición |
| --- | --- | --- | --- |
| Clientes | /clientes | /clientes/nuevo | /clientes/:id y /clientes/:id/editar |
| Conductores | /conductores | /conductores/nuevo | /conductores/:id y /conductores/:id/editar |
| Vehículos | /vehiculos | /vehiculos/nuevo | /vehiculos/:id y /vehiculos/:id/editar |

Administrator y Administrative tienen navegación OPERACIONES y guard RequireCatalogAccess; Usuarios conserva RequireAdministrator. La API sigue siendo la autoridad de permisos. Se actualizan títulos, contexto de navegación móvil y retorno seguro después de autenticarse. El panel solo cambia su nota de módulos disponibles.

## Componentes y contratos

CatalogListPage, CatalogFormPage y CatalogDetailPage comparten flujo y configuración tipada por recurso (model.ts); CatalogStatusDialog confirma activación/desactivación. Se reutilizan AppLayout, TextField, Dialog, Icon, Notice, PageHeading, StatusBadge, Spinner, LoadingBlock y EmptyState. El icono de vehículo usa el mismo sistema SVG del proyecto.

types/catalogs.ts refleja los DTO existentes. services/catalogs.ts construye rutas/solicitudes y usa el único cliente api.ts, con cookies del mismo origen, CSRF, cancelación y errores. Operaciones: GET colección/detalle, POST creación, PUT datos completos y PATCH /status. No hay DELETE, entidades EF ni actor/estado editable en cuerpos POST/PUT.

- [Convenciones](../api/catalog-conventions.md)
- [Clientes](../api/customers-contracts.md)
- [Conductores](../api/drivers-contracts.md)
- [Vehículos](../api/vehicles-contracts.md)

## Búsqueda y consultas

La URL conserva buscar, estado y pagina. Se envían page, pageSize=10, search e isActive (omitido para todos los estados). Cambiar filtros reinicia la página; la búsqueda espera 300 ms y cancela solicitudes obsoletas. Count y resultados provienen del servidor; no hay filtro sobre la página local.

Cada montaje o revisión vuelve a consultar. Crear/editar navega a una ficha leída del servidor, con aviso de éxito; volver al listado conserva filtros y obtiene datos nuevos. Cambiar estado espera la respuesta y vuelve a leer la ficha. Si el total filtrado reduce el número de páginas, el listado reemplaza la URL por la última página válida y consulta de nuevo. Sin coincidencias se ofrece limpiar filtros; errores permiten reintento explícito.

## Formularios

Nombre y apellido hasta 100; teléfono hasta 30. Correo de cliente opcional, hasta 254, normalizado a null si está vacío. Licencia hasta 50. Placa requerida hasta 20, recortada y en mayúsculas; descripción hasta 200; capacidad entera entre 1 y 2147483647. No hay validaciones de unicidad de contactos/licencias ni formato telefónico nuevo.

Campos obligatorios con asterisco, etiquetas vinculadas, mensajes asociados por aria-describedby y foco en el primer inválido. Valores se conservan ante fallos. El botón se deshabilita y un guard ref impide incluso dos envíos en el mismo ciclo de React. Cancelar durante el envío no dispara otra operación. El servidor valida siempre, incluso después de pasar las comprobaciones locales.

## Errores y seguridad

El transporte existente traduce catalog_not_found, duplicate_license_plate, catalog_in_use y catalog_concurrency_conflict a español. ApiError conserva únicamente nombres de campos para asociar errores, nunca mensajes internos de validación SQL. La placa duplicada se marca también en su campo. Los fallos de estado mantienen el diálogo abierto y el estado previo hasta respuesta satisfactoria.

401 limpia la sesión; 403 muestra permiso/CSRF; 409 conserva el formulario. No hay reintentos automáticos de escrituras ni credenciales en almacenamiento web. No se muestran trazas, SQL, payloads o mensajes internos del servidor. El estado lógico conserva el historial; la coordinación de actividad/asignación de Fase 05 sigue pendiente en backend y no se presenta como una funcionalidad nueva de esta fase.

## Pruebas

Vitest prueba validaciones, solicitudes, filtros/paginación, errores, estados de carga/vacío/error, cancelación, espera de búsqueda, doble envío, conservación tras fallo, navegación tras guardar y corrección de página vacía. jsdom se usa solo como dependencia de desarrollo para montar componentes React reales; no se añade otra biblioteca de interfaz ni un segundo cliente HTTP.

Las comprobaciones reales del navegador usan API y SQL Server temporales, nunca datos permanentes. Matriz de ejecución y límites en [informe de fase](phase-04c-report.md); imágenes en [evidencias](../evidence/catalogs/README.md).
