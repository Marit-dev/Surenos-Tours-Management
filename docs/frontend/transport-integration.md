# Integración del frontend de servicios de transporte

## Pantallas y contratos

La Fase 05B conserva el menú blanco, fondo crema, logo original, tipografía y paleta existentes. No incorpora dependencias. Administrator y Administrative acceden mediante la protección de rutas existente; la API mantiene la autorización definitiva.

| Ruta | Pantalla |
| --- | --- |
| `/servicios` | Búsqueda global, filtros, total filtrado y páginas de diez registros |
| `/servicios/nuevo` | Formulario único con información general, ida, regreso condicional e importe |
| `/servicios/:id` | Estado, itinerario actual, seguimiento, acciones e historial separado |
| `/servicios/:id/editar` | Edición y asignación exclusivamente en Pendiente |

El adaptador `services/transport.ts` reutiliza `api.ts`, su prefijo `/api`, cookie HttpOnly, token CSRF en memoria y manejo de sesión. Integra los nueve contratos de [Fase 05A](../api/services-contracts.md):

| Método | Endpoint sin prefijo `/api` | Uso |
| --- | --- | --- |
| GET | `/services` | Listado filtrado/paginado |
| GET | `/services/{id}` | Ficha y versión actual |
| POST | `/services` | Registro |
| PUT | `/services/{id}` | Edición pendiente |
| GET | `/services/availability` | Recursos por intervalo y pasajeros |
| POST | `/services/{id}/confirm` | Confirmación y cuenta por cobrar única |
| POST | `/services/{id}/cancel` | Cancelación con motivo |
| POST | `/services/{id}/legs/{legId}/start` | Inicio |
| POST | `/services/{id}/legs/{legId}/complete` | Finalización |

Los identificadores se codifican y las consultas usan URLSearchParams. No hay datos de demostración ni clientes HTTP alternativos en el producto. La selección de clientes consulta el catálogo real con búsqueda y paginación: activos en el formulario y todos en el filtro. No descarga el catálogo completo.

## Componentes y consultas

Se reutilizan AppLayout, protección de sesión/roles, PageHeading, TextField, Dialog, Icon, Notice, LoadingBlock, Spinner y formatos existentes. `useResource` extrae la consulta cancelable antes privada de catálogos sin cambiar su comportamiento. Las consultas llevan clave, AbortController y espera de 300 ms; resultados obsoletos no sustituyen la selección actual.

CustomerPicker, SelectField y OperationalBadge se comparten dentro del módulo. El formulario usa secciones, etiquetas y errores asociados; enfoca el primer campo inválido. Los diálogos conservan su gestión de foco y retorno. Los estados de espera y el guard con referencia previenen doble envío. La tabla puede desplazarse dentro de su región en móvil, sin ampliar el ancho de la página.

## Enumeraciones, fechas e importes

Las enumeraciones numéricas se tipan y traducen centralmente en `model.ts`: viaje 1 Solo ida / 2 Ida y vuelta; moneda 1 DOP / 2 USD; trayecto 1 Ida / 2 Regreso; estado 1 Pendiente / 2 Confirmado / 3 En proceso / 4 Completado / 5 Cancelado. No se envían etiquetas españolas al contrato.

Los controles de horario representan America/Santo_Domingo y se convierten explícitamente a instantes ISO UTC mediante Intl y partes de calendario. No dependen de interpretar una fecha sin zona con la zona local del equipo. La edición conserva el instante original, incluidas fracciones, si su horario no se cambia. Salida anterior a llegada; regreso no anterior a la llegada de ida. Las fechas inválidas se rechazan antes de consultar o guardar.

Los filtros `desde` y `hasta` son días de Santo Domingo. El extremo final inclusivo se envía como medianoche del día siguiente, conforme al intervalo del backend. `dueDate` es una fecha de calendario `YYYY-MM-DD`, sin conversión a UTC. Los controles nativos de fecha pueden mostrar el orden de componentes y AM/PM según la configuración del navegador; su significado y conversión siguen siendo Santo Domingo.

Se admite un precio positivo con hasta dos decimales. La validación usa centavos BigInt y verifica la conversión al número JSON para evitar redondeos silenciosos al escribir. Limitación: ciertos importes extremos admitidos por decimal(18,2) no tienen representación fiel con el contrato JSON numérico de JavaScript y se rechazan en el formulario. Los importes leídos siguen el contrato numérico existente. Se presentan DOP y USD por separado, sin conversión ni suma entre monedas.

## Disponibilidad y concurrencia

La disponibilidad se consulta por trayecto con pasajeros, salida, llegada y exclusión del propio trayecto al editar. Cambiar estos campos invalida la consulta anterior. Se mantienen los IDs elegidos para que el usuario vea qué dejó de estar disponible; se señalan y bloquean antes de enviar hasta corregirlos o dejarlos sin asignar. Se permite actualizar disponibilidad manualmente conservando el borrador. No se afirma una reserva a partir de esa consulta: el servidor vuelve a comprobar capacidad, estado y solapamientos bajo su protocolo transaccional.

`rowVersion` se trata como cadena opaca. Cada mutación usa la versión de la respuesta que originó la acción y adopta la nueva respuesta al tener éxito. Un 409 de versión conserva el formulario y no sustituye automáticamente el token ni reenvía cambios. Recargar exige aceptar el descarte. En un diálogo se avisa que consultar la versión actual descarta el motivo o vencimiento local.

No se reintentan escrituras automáticamente. Si una creación tiene resultado incierto por red o error 5xx, se impide reenviar hasta consultar el listado y decidir expresamente otro intento. Esto reduce duplicados sin inventar una clave de idempotencia que el contrato de creación no ofrece.

## Acciones y límites

Se combinan `availableActions`, estado y rol. Ambos roles pueden crear, editar pendientes, confirmar, iniciar/completar y cancelar pendientes. Solo Administrator ve cancelar un confirmado. No hay edición ni reasignación después de confirmar; tampoco cancelación en proceso o finalizada. El regreso se inicia después de completar la ida. El servidor conserva la autoridad sobre autorización, concurrencia e idempotencia.

La ficha cuenta exclusivamente los trayectos actuales; los retirados se muestran en un bloque histórico sin acciones. La cuenta por cobrar se presenta como referencia vinculada obtenida de la API, sin inferir saldo, pago, ingreso o estado financiero. La confirmación no registra ingresos. Los futuros módulos financieros deben coordinar sus escrituras con `SurenosTours.Operations`, según la documentación del backend.

Pruebas, límites de la revisión y estado del trabajo: [informe](phase-05b-report.md). Capturas: [inventario](../evidence/transport/README.md).
