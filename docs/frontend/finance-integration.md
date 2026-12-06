# Integración financiera del frontend — Fase 06B

React integra los 22 endpoints existentes de [contratos financieros](../api/financial-contracts.md), sin cambios de backend, esquema, migraciones ni dependencias. Las [reglas financieras](../finance/business-rules.md) y el protocolo transaccional `SurenosTours.Operations` siguen siendo autoridad del servidor.

## Rutas y composición

| Módulo | Rutas privadas | Presentación |
| --- | --- | --- |
| Ingresos | `/ingresos`, `/ingresos/nuevo`, `/ingresos/:id` | Tabla de entradas, importe destacado, ficha y anulación |
| Gastos | `/gastos`, `/gastos/nuevo`, `/gastos/:id` | Tabla de salidas, categoría, ficha y anulación |
| Cuentas por cobrar | `/cuentas-por-cobrar`, `/cuentas-por-cobrar/:id` | Tarjetas, saldo principal, progreso, historial y cobros |
| Cuentas por pagar | `/cuentas-por-pagar`, `/cuentas-por-pagar/nuevo`, `/cuentas-por-pagar/:id` | Tarjetas, obligación, saldo principal, historial y pagos |
| Categorías | `/categorias-gastos`, `/categorias-gastos/nuevo`, `/categorias-gastos/:id`, `/categorias-gastos/:id/editar` | Cuadrícula compacta, nombre, estado y acciones |

Se conservan menú blanco, fondo crema, logo original, fuentes, paleta y controles existentes. No hay indicadores globales calculados sobre una página, conversión de monedas, datos de demostración incorporados al producto ni nuevos campos de base de datos. El enlace de la ficha del servicio utiliza el identificador real de su cuenta por cobrar.

`types/finance.ts` refleja DTO y enumeraciones; `services/finance.ts` utiliza exclusivamente el cliente HTTP existente. `features/finance` agrupa consultas y escrituras, validaciones, selectores paginados, filtros, formularios, fichas y componentes financieros reutilizados. No se incorpora otro cliente HTTP ni almacenamiento de credenciales.

## Contratos, permisos y seguridad

Los cinco recursos usan consultas paginadas del servidor, diez elementos por página, filtros persistentes en URL y búsqueda con debounce. Se reinicia la página al cambiar filtros y se cancelan lecturas obsoletas. Los selectores de categorías y servicios también consultan páginas del servidor; para registrar gastos/pagos solo admiten categorías activas. Las consultas históricas conservan referencias inactivas.

Administrator y Administrative consultan y registran operaciones permitidas. Las anulaciones se ofrecen exclusivamente a Administrator y respetan la elegibilidad del recurso. Las guardas de rutas complementan, sin sustituir, la autorización de API. Todas las mutaciones usan cookies de sesión y protección CSRF del cliente existente. No se envían actor, saldos, estados calculados ni roles desde los formularios.

Una confirmación de servicio genera la cuenta por cobrar; no genera ingresos. No existe creación manual de cuentas por cobrar. El registro de ingreso independiente no permite asociarlo directamente a servicios: anticipos de servicios pendientes e ingresos adicionales directos continúan restringidos por las políticas provisionales. Los cobros proceden de cuentas de servicios elegibles confirmados. Crear una obligación no registra un gasto. Cada cobro o pago realiza una sola petición y utiliza la respuesta oficial para actualizar saldo e historial. No se ejecuta un segundo POST a ingresos/gastos.

Las asociaciones canónicas se presentan con `accountId`, `resolvedServiceId` y `serviceCode`; no se duplica un movimiento como directo al servicio. Los servicios cancelados no se seleccionan para nuevas asociaciones. Anular una cuenta requiere ausencia de abonos vigentes; la cuenta por cobrar sigue el ciclo de cancelación del servicio. La anulación de movimientos conserva historial y motivo, sin simular devolución bancaria.

## Dinero, fechas y concurrencia

Las monedas DOP y USD permanecen separadas. Los abonos fijan la moneda de su cuenta. Los campos monetarios admiten importes positivos con punto y hasta dos decimales; las estimaciones usan centavos enteros/BigInt y se identifican como orientativas. Importe original, total vigente, saldo, estado y vencimiento proceden de la API. El saldo nominal de una cuenta anulada se presenta como histórico no exigible y no habilita abonos ni progreso de cobro.

El contrato JSON actual utiliza números. Si un importe de cuenta no puede convertirse con seguridad a centavos enteros dentro de `Number.MAX_SAFE_INTEGER`, la interfaz deshabilita el abono: evita prometer precisión que el contrato no ofrece. No se modifica el backend para ampliar este límite.

Las horas de operaciones se interpretan y muestran en `America/Santo_Domingo`, enviando un instante con offset explícito. Los filtros de movimientos convierten el día final inclusivo en el comienzo del día siguiente exclusivo. Los vencimientos `DateOnly` permanecen literales, sin desplazamiento por zona horaria. No cambia el almacenamiento temporal del backend.

Cobros, pagos y anulaciones conservan el `rowVersion` opaco del recurso correspondiente. El bloqueo inmediato de envío impide doble clic concurrente. Ante 409 se conserva el formulario, se bloquea el reenvío y se consulta el saldo actual sin sustituir silenciosamente la versión original; el usuario debe cerrar y actualizar antes de preparar otra operación. No hay reintentos automáticos de escrituras. Ante resultado incierto de red/servidor, se exige revisar registros y confirmar explícitamente antes de habilitar otro intento. Esta protección del formulario no equivale a una clave de idempotencia persistente entre pestañas o sesiones.

## Accesibilidad y errores

Etiquetas y ayudas vinculadas, campos obligatorios, foco en el primer error, diálogos nativos, mensajes en español, estados de carga y controles deshabilitados durante escrituras. Los estados tienen texto además de color; el progreso tiene nombre accesible. Las fichas y formularios se apilan en móvil; las tablas conservan desplazamiento interno. Se reutilizan traducciones de errores y controles de sesión existentes.

La validación automatizada y los recorridos reales están detallados en el [informe de Fase 06B](phase-06b-report.md). Las capturas usan exclusivamente datos sintéticos y se catalogan en [evidencias](../evidence/finance/README.md).
