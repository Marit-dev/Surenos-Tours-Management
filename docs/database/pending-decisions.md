# Decisiones pendientes y decisiones técnicas de la Fase 02

## Actualización vigente — Fase 06A

Cobros/pagos, prevención de sobrepagos concurrentes, estados/saldos derivados, categorías e ingresos/gastos y anulaciones auditadas quedan implementados sin cambio de esquema. Comparten Serializable/applock SurenosTours.Operations con transporte. Correcciones: anular y registrar nuevo; no editar movimientos ni eliminar. La cuenta por cobrar conserva su ciclo de vida coordinado con el servicio. Categorías conservan nombre no único y acreedor textual sin catálogo adicional.

Pendiente empresarial: anticipos antes de confirmar e ingresos adicionales directos que no sean el precio acordado; ajustes de cuentas por cobrar de servicios completados; referencias bancarias únicas, reembolsos y políticas fiscales. No se habilitan ingresos directos de servicios sin una distinción inequívoca. Persisten mínimos privilegios SQL, reportes avanzados y las políticas operativas provisionales. Las secciones históricas siguientes deben interpretarse con esta actualización y las [reglas vigentes](../finance/business-rules.md).

## Evolución operativa — Fase 05A

El contenido de Fase 02 conservado abajo es histórico. Confirmación atómica con cuenta única, máquina de estados, capacidad, disponibilidad, orden de retorno, auditoría y coordinación con catálogos ya están implementados en Fase 05A. La autenticación y roles se implementaron en Fase 03 y las interfaces de usuarios/catálogos en Fase 04. UTC con DateTimeOffset se conserva; la presentación se fija en America/Santo_Domingo y no en la zona del servidor.

Decisiones técnicas actuales: código provisional SRV- más 26 hex de Guid, protegido por UNIQUE; bloqueo SQL transaccional común conservador y Serializable; rowVersion obligatorio; no reintentos automáticos de escrituras; edición completa y asignación solo Pending; historial de Return retirado sin eliminación física; cuenta automática no equivale a ingreso. No hay migración nueva. Detalles en [concurrencia](../transport/availability-and-concurrency.md).

Pendiente de validar con el propietario: cancelación Confirmed solo Administrator sin actividad financiera vigente; bloqueo de cancelación InProgress/Completed; edición/reasignación tras confirmar; consecutivos sin margen; cómputo de pasajeros/capacidad sin equipaje o acompañantes adicionales; código comercial definitivo. Estas políticas están implementadas como provisionales y no se atribuyen a una decisión empresarial confirmada.

Siguen pendientes los módulos de movimientos, anticipos/abonos, prevención de sobrepagos, devoluciones, reclasificaciones, estados financieros, reportes, mínimos privilegios SQL y reglas de preparación/traslado/mantenimiento/licencias. Los futuros escritores financieros deberán usar el protocolo de concurrencia o uno compatible. No se implementan en Fase 05A. [Ciclo de vida](../transport/service-lifecycle.md).

## Decisiones técnicas adoptadas

| Decisión implementada | Justificación y consecuencia |
|---|---|
| Guid para PK de dominio y ApplicationUser/roles | Generación de IDs antes de persistir y un único tipo para referencias de responsables; claves compuestas estándar de Identity se conservan |
| Entidades con setters privados y constructores/métodos validados | Mantiene reglas locales en Domain sin depender de EF, Identity o servicios web |
| Infrastructure usa ApplicationDbContext : IdentityDbContext<ApplicationUser, IdentityRole<Guid>, Guid> | Integra tablas y relaciones de usuario en la capa externa; Domain solo conoce IDs |
| Un servicio conserva el precio total y una única cuenta por cobrar opcional | Representa ida y vuelta como un servicio y deja el alta de cuenta al futuro proceso transaccional de confirmación |
| Vínculo canónico: cuenta o servicio directo por movimiento | Evita duplicar servicio en abonos y evita inconsistencias con cuentas por pagar cuyo servicio es nullable. Los informes deberán consultar ambos caminos |
| FK compuestas de cuenta y Currency | La igualdad de moneda del abono se valida también en SQL Server, no solo mediante un método C# |
| decimal(18,2), monedas como varchar(3) con collation binaria | Precisión monetaria explícita y valores DOP/USD exactos. Importes inmutables mediante API pública del dominio |
| UTC con DateTimeOffset; vencimientos DateOnly | Horarios comparables sin perder el instante; vencimiento representa un día. La zona de visualización está pendiente |
| rowversion en servicio y cuatro registros financieros | Detecta actualizaciones concurrentes del mismo registro. No soluciona por sí solo inserciones concurrentes de abonos ni sobrepagos |
| NO ACTION para todas las FK | Impide cascadas incluso en Identity y conserva referencias históricas; el ciclo de vida de usuarios/roles se tratará mediante desactivación |
| FK de responsables nullable | Permite eventos del sistema y futuros procesos automáticos sin crear usuarios ficticios; no permite atribuir automáticamente todas las operaciones |
| Anulación explícita y auditoría append-only a través de SaveChanges | Conserva datos en el flujo EF normal. SQL directo queda fuera de esa barrera; permisos y política de producción pendientes |
| Sin seeds ni credenciales iniciales | No inventar propietario, empleados, roles, categorías o claves de acceso |
| Herramienta local dotnet-ef 10.0.15 y proveedor de diseño | Migración/script reproducibles con la misma versión de EF Core. User Secrets y EnvironmentVariables solo soportan configuración de diseño, sin credenciales versionadas |
| Generador de documentación fuera de la solución principal | Recorre el modelo real para producir diccionario y Mermaid; no agrega dependencias NuGet propias ni funcionalidades al sistema |

## Validación pendiente con el propietario

1. Datos de clientes: si se exige documento de identidad, nacionalidad, dirección u otros campos; unicidad y protección de esos datos. Actualmente solo nombres, apellidos, teléfono y correo opcional.
2. Código de servicio: formato, prefijos, secuencia, reinicios por año y responsable de asignación. Actualmente es texto obligatorio, único y normalizado en C#.
3. Placas y licencias: formatos dominicanos admitidos, unicidad de licencias y reglas de vigencia. Solo la placa es única actualmente.
4. Precio acordado: qué incluye, descuentos, cambios posteriores a confirmación, costos extra y reglas de autorización. La cuenta copia el precio al construirse; no se sincroniza automáticamente si se modifica por SQL.
5. Anticipos: si pueden registrarse antes de confirmar. Actualmente una cuenta se puede construir explícitamente y recibir abonos; **no** existe aún un flujo que exija confirmación antes de ello.
6. Sobrepagos: rechazar, permitir crédito a favor o tratamiento excepcional. Actualmente se representan y el saldo puede ser negativo; ninguna devolución es automática.
7. Cancelaciones, reembolsos y anulación: permisos, motivos, plazos y efecto de anular una cuenta con movimientos. No se revierte ni anula otro registro automáticamente.
8. Vencimientos: obligatorios u opcionales, vencimiento el mismo día y precedencia del estado financiero ante anulaciones o saldos negativos.
9. Monedas y reportes: moneda preferida por servicio/costo, fuentes y fecha de tipos de cambio, redondeos y ajustes. Actualmente abonos en la moneda de la cuenta, sin conversión.
10. PaymentMethod provisional: Cash, BankTransfer, Card y Other. Validar métodos realmente aceptados y si se requieren referencias externas/bancarias únicas.
11. Acreedores y categorías: catálogo inicial, si se necesitarán proveedores como entidad y unicidad de nombres de categorías. Actualmente acreedor textual y categorías sin seed ni índice único.
12. Pasajeros/capacidad: cómputo del conductor/acompañantes, equipaje y tolerancias. Aún no se compara la capacidad con pasajeros.
13. Operación: margen entre viajes, duración estimada, zonas horarias de operación, traslado previo, orden del retorno, mantenimiento, licencias y reasignaciones.
14. Usuarios: propietario y administrativos son perfiles confirmados, pero faltan permisos precisos, mecanismo de alta, MFA y política de bajas.
15. Auditoría: eventos obligatorios, retención, acceso y contenido seguro. No registrar contraseñas, tokens ni documentos personales completos en Description.
16. SQL Server de desarrollo/producción: versión parcheada, edición, backups, collation, TLS y cuentas de mínimo privilegio. La instancia local disponible es Express 2022 16.0.1000.6, verificada solo para pruebas aisladas; no se prescribe como producción.

## Decisiones de implementación pendientes de Application

- Estrategia transaccional de confirmación y creación idempotente de una cuenta por cobrar.
- Estrategia de aislamiento/bloqueo por cuenta para evitar sobrepagos y resolver conflictos; rowversion de movimientos no protege sumas concurrentes.
- Máquina de estados operativos, cancelaciones, reservas y conflictos de asignación.
- Política de correcciones, reclasificación y eliminación mediante permisos SQL. La existencia de NO ACTION no vuelve inmutables todas las filas.
- Identidad del actor y escritura de auditoría en la misma transacción de cada caso de uso.
- Consultas/proyecciones financieras por servicio que unan asociación directa y asociación vía cuenta sin duplicar movimientos.

No se requieren estas decisiones para revisar la migración inicial. Sí se requieren antes de exponer casos de uso financieros u operativos.
