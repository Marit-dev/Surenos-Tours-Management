# Fase 05B — Frontend de servicios de transporte

Revisión del 4 de diciembre de 2026. Rama `feature/frontend-transport-services`, basada en dev `cde161ffa519fda17d94d9ffd5f1e441e9b57d76`. Sin commits, pushes, integración ni despliegues durante esta implementación.

## Implementación y ajustes

Cuatro rutas de servicios integran los nueve endpoints reales. Listado con filtros/búsqueda/paginación en servidor, selector paginado de clientes, formulario único dinámico, disponibilidad por trayecto, edición pendiente, ficha, confirmación, cancelación motivada y seguimiento de ida/regreso. Se conserva la identidad visual aprobada. No se añaden paquetes, funciones financieras ni datos de demostración al producto.

La revisión real motivó añadir un botón para refrescar disponibilidad sin perder el borrador y limpiar errores locales del formulario al modificar campos. Se conservan recursos invalidados para corregirlos explícitamente. La navegación entre fichas reinicia su estado local. Un conflicto no reemplaza la versión ni reenvía la escritura. Una creación de resultado incierto exige revisión explícita del listado antes de otro intento.

Detalles técnicos y límites de importes/fechas: [transport-integration.md](transport-integration.md).

## Verificaciones automáticas

| Comprobación | Resultado |
| --- | --- |
| Backend Release | Compilación correcta, sin advertencias ni errores |
| Unitarias backend | 58 aprobadas |
| Integración backend, SQL Server real | 80 aprobadas, cero omitidas |
| Frontend | 93 aprobadas en nueve archivos, incluidas las 43 anteriores |
| TypeScript estricto, lint, build | Correctos |

Resultados backend guardados localmente en TRX `phase05b` bajo TestResults, ignorado por Git. Las fixtures SQL crean bases independientes. Una ampliación del test de refresco requirió avanzar los 300 ms del debounce simulado antes de comprobar la nueva consulta; corregida la espera, las 93 pruebas pasan. No se redujeron aserciones ni validaciones del producto.

Las nuevas pruebas cubren contratos, enumeraciones, errores, conversión temporal con zonas de equipo distintas, validación decimal, composición de payload, transiciones/permisos, búsqueda/paginación, cancelación de consultas, recursos invalidados, doble envío, versión obsoleta, vencimiento literal y resultado incierto de creación.

## Navegador y SQL temporal

API 5086 y Vite 5186 se ejecutaron contra una base nueva `SurenosTours_Phase05B_` con sufijo GUID. Se sembraron quince servicios pendientes, clientes y recursos inequívocamente de prueba. Dos cuentas temporales tienen contraseñas aleatorias mantenidas en memoria; el usuario realiza el acceso mediante suministro loopback temporal, sin logs de credenciales. No se modifican datos, configuración ni credenciales de SurenosToursManagementDev.

| Escenario real con Administrator | Resultado observado |
| --- | --- |
| Acceso y restauración | Acceso manual y recargas autenticadas correctos |
| Registro de ida | Creado desde React, DOP 1,250.50, cliente paginado y recursos |
| Registro de ida y vuelta | Creado desde React, USD 160, dos intervalos |
| Edición de pendiente | Cambio de origen persistido y recargado |
| Recursos y capacidad concurrente | Reducción de capacidad desde catálogo en otra vista; guardado rechazado por API, borrador conservado y disponibilidad refrescada |
| Solapamiento concurrente | Otro formulario reservó los recursos; creación rechazada con resource_unavailable y valores conservados |
| Versión obsoleta | Edición desde dos vistas; 409, sin sustitución del token ni pérdida del cambio local; recarga con descarte explícito |
| Confirmación | Cuenta enlazada; vencimiento de calendario 2031-02-10 |
| Ida completa | Inicio/finalización y recarga, 1 de 1 completado |
| Ida y vuelta | Completar ida mantuvo En proceso, 1 de 2; completar regreso finalizó 2 de 2 |
| Cancelación | Confirmado cancelado por Administrator con motivo obligatorio |
| Historia | Retirar regreso pendiente conservó trayecto histórico sin contarlo en progreso |
| Filtros y páginas | Segunda página real; búsqueda global reinicia página; estado/tipo/moneda/fecha inclusiva y persistencia de URL; filtro de cliente devuelve sus dos servicios |
| Móvil | Listado, formulario y ficha a 390×844 solicitado; ancho útil 375, scrollWidth 375 |

Consulta SQL de control tras esas operaciones: 17 servicios, 4 cuentas por cobrar, 0 duplicados por servicio y 0 ingresos. Estados: 13 pendientes, 1 confirmado, 2 completados y 1 cancelado. La cuenta del confirmado cancelado permanece enlazada; la UI no inventa su saldo ni su estado financiero.

## Comprobación de Administrative y cierre

El usuario inició sesión manualmente como Personal de pruebas. Mi cuenta mostró Activo y Personal administrativo. En un servicio confirmado no aparecieron Editar ni Cancelar; Iniciar sí estuvo disponible. El rol inició y completó ese trayecto correctamente. También canceló el pendiente SRV-PRUEBA-13 con motivo, sin generar una cuenta por cobrar. El acceso directo a `/usuarios` mostró Acceso restringido y la navegación no incluyó Usuarios. Se cerró la sesión desde la interfaz.

Conteos SQL finales: 17 servicios, 4 cuentas por cobrar, cero duplicados y cero ingresos. Estados finales: 12 pendientes, 3 completados y 2 cancelados. La inspección se realizó antes de retirar la base temporal.

Los cuatro procesos auxiliares propios (API, Vite, suministro de credenciales y fixture) se detuvieron. Se eliminó exclusivamente la base temporal cuyo nombre validaba el prefijo y GUID generado por esta revisión; se retiró su archivo local de conexión. Los puertos 5086, 5087 y 5186 quedaron sin listeners. Las cuentas y sus contraseñas temporales dejaron de estar disponibles. SurenosToursManagementDev no fue modificada.

## Limitaciones explícitas

- El conflicto de versión se ejecutó en dos vistas con snapshots distintos de la misma sesión autenticada. No equivale a dos perfiles con cookies independientes; las pruebas SQL backend cubren la concurrencia del servidor. Queda pendiente esa variante manual de sesiones independientes.
- No se cambió la zona del navegador real. Las conversiones independientes de la zona del equipo están cubiertas por pruebas automatizadas; en la interfaz se comprobaron horarios guardados y recargados en Santo Domingo.
- Las capturas de página completa agotaron el tiempo de la herramienta. Se usan capturas reales del viewport, revisadas después de la carga, sin montajes de datos. Algunas capturas iniciales de carga o diálogos aún procesándose fueron descartadas o reemplazadas.
- La conexión SQL desde el sandbox no alcanza la instancia local. La inspección autorizada fuera del sandbox sí devolvió los conteos indicados. No se trata de un fallo de la API.
- Al recoger la salida del servidor se observaron trazas OperationCanceledException en el manejador de errores al cancelar solicitudes. Las lecturas frontend se cancelan intencionalmente al quedar obsoletas; los flujos comprobados terminaron correctamente. Se deja registrada esta salida del manejador existente para revisión de observabilidad del backend, que no se modificó en esta fase.

## Archivos y alcance

Nuevos: `features/transport` (listado, formulario, ficha, selector, controles, modelo, consultas y pruebas), `types/transport.ts`, `services/transport.ts` y sus pruebas, `hooks/useResource.ts`, los dos documentos de frontend y el inventario/capturas de transporte.

Modificados: App.tsx (rutas), AppLayout.tsx (navegación), LoginPage.tsx (retorno interno), HomePage.tsx (alcance disponible), api.ts (mensajes de errores), useCatalogs.ts (consulta compartida), index.css (estilos del módulo) y README raíz/frontend (enlaces). Backend, esquema, snapshot, migraciones, paquetes, archivos de dependencias y logo sin cambios.

Al terminar la implementación el 4 de diciembre, Git permanecía en `feature/frontend-transport-services`, HEAD `cde161ffa519fda17d94d9ffd5f1e441e9b57d76`, con modificaciones sin stage y sin commits, pushes ni integración. `git diff --check` correcto. Comparación de backend/database y manifests/lock de frontend: sin cambios. La revisión de archivos de texto cambiados no encontró patrones de claves privadas, tokens o contraseñas incrustadas; tampoco hay archivos locales, dependencias o compilaciones entre los cambios. Las veinte capturas se revisaron visualmente y contienen únicamente datos de prueba. Los auxiliares permanecen bajo `.local`, ignorado por Git.

## Cierre autorizado — 5 de diciembre de 2026

La revisión final se limita a la Fase 05B, sin cambios funcionales adicionales. Se revisaron el diff completo, archivos nuevos, contratos numéricos y los nueve endpoints, permisos por estado/rol, horarios de Santo Domingo, vencimiento de calendario, disponibilidad orientativa y rowVersion opaco. Backend, esquema, snapshot, migraciones, dependencias, lockfile y logo permanecen intactos respecto de dev.

La actualización de referencias confirmó dev local/origin en `cde161ffa519fda17d94d9ffd5f1e441e9b57d76`, sin divergencia; la rama de frontend aún no existía en origin. main permanece en `7d9b81d66f3bce7a0d41db59635b11e18ce2a24e`. Un solo worktree, sin trabajo concurrente identificado. La revisión de las veinte capturas conserva el resultado de privacidad: únicamente datos sintéticos, sin credenciales, tokens o cookies.

Se ejecutaron de nuevo, antes del commit:

- Compilación Release: cero errores y advertencias.
- Backend: 58 unitarias y 80 integración con SQL Server real; 138 aprobadas, cero fallos y cero omitidas. TRX locales con prefijo `phase05b-close`.
- Frontend: 93 pruebas aprobadas en nueve archivos, TypeScript estricto, lint y build correctos.
- Revisión de alcance, secretos/archivos locales y `git diff --check`: correctas.

Los comandos de Git y compilación requirieron ejecución fuera del sandbox: inicialmente fetch no podía escribir FETCH_HEAD y la compilación terminaba sin diagnóstico de error. La compilación autorizada y las pruebas posteriores finalizaron correctamente. SQL se configuró mediante variable de proceso con autenticación integrada hacia master; las fixtures crearon y retiraron exclusivamente sus bases generadas. No se modificaron datos reales ni credenciales de desarrollo.

No se repitieron las pruebas manuales de navegador porque no hubo cambios que invalidaran las evidencias. Se conservan todas las limitaciones anteriores, incluida la prueba de versión entre dos vistas de una sesión y la observabilidad de solicitudes canceladas. No se abordaron problemas secundarios ni se añadieron funcionalidades.

Procedimiento autorizado de integración: commit `feat: implement transport services frontend`, publicación de `feature/frontend-transport-services` con seguimiento, avance de dev exclusivamente mediante fast-forward, nueva ejecución de compilación/pruebas backend y verificaciones frontend sobre dev y publicación de dev. Cualquier cambio inesperado en origin debe detener ese avance; no se permite force push, modificar main ni eliminar ramas. El hash efectivo y el estado final se entregan en el resumen de cierre y pueden comprobarse con `git log -1`, `git branch -vv` y `git status`.
