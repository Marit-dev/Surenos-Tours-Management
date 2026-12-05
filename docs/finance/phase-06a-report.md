# Fase 06A — Backend financiero

Implementación del 5 de diciembre de 2026 en `feature/financial-management`, creada desde dev actualizado `8e9e17021cbe0ad8aefa29d04d86f87658a4f492` (Fase 05B integrada). Durante la implementación no se realizaron commits, pushes ni despliegues; la integración se autorizó después para el cierre descrito al final. Prioridad de entrega: 6 de diciembre de 2026, conservando las pruebas de integridad.

## Resultado y alcance

22 endpoints: cinco de categorías, cuatro de ingresos, cuatro de gastos, cuatro de cuentas por cobrar/cobros y cinco de cuentas por pagar/pagos. Altas monetarias con asociaciones canónicas; obligaciones sin movimiento automático; libros paginados, saldos/estados derivados y anulaciones con motivo. Aplicación lista para integrar React mediante [contratos](../api/financial-contracts.md); no se desarrolló frontend financiero.

Se reutiliza el esquema existente. Se agregan métodos de categoría y de metadatos de cuenta, sin nuevas propiedades persistidas. Domain no incorpora dependencias. Todas las escrituras financieras usan Serializable y SurenosTours.Operations antes de validar; movimiento, versión y auditoría son atómicos. No hay reintentos automáticos, eliminación física ni saldos editables.

## Pruebas y problemas corregidos

Las nuevas pruebas unitarias cubren límites decimal(18,2), enumeraciones/texto/fecha, estados derivados, métodos de categoría y recuperación del saldo al anular. Las pruebas HTTP usan cookies/CSRF reales contra SQL Server con fixtures nuevas y GUID, nunca la base permanente. Cubren:

- CRUD/estado de categorías, historial y rechazo de categorías inactivas o ausentes en gastos/pagos.
- Ingresos y gastos independientes; gasto directo y obligación por servicio; rechazo de asociaciones ambiguas y servicios cancelados.
- Cobros/pagos parciales y totales, anticipos sobre servicios confirmados, moneda incompatible, sobrepago, versión obsoleta y ausencia de doble movimiento.
- Anulación/restauración de saldos, permiso Administrator, repetición reconocida, cuenta con actividad y protección del ciclo de vida de cuenta por cobrar.
- Carreras reales desde sesiones independientes: dos cobros, dos pagos, cobro/cancelación, gasto u obligación/cancelación, pago/anulación de cuenta, cobro/anulación de movimiento y gasto/desactivación de categoría.
- Fallos SQL inducidos en inserción de movimiento o auditoría, verificando rollback de cuenta, versión, movimiento y auditoría.
- Autenticación, permisos, CSRF, filtros, búsqueda literal, período, monedas, vencimiento, paginación e historial sin duplicación de asociaciones.
- Rechazo de campos HTTP desconocidos, saldo suministrado, cuenta por cobrar manual y fechas sin zona; ejecución real de proyecciones en SQL.

La primera ejecución financiera detectó que las proyecciones con constructores de records no se traducían al ordenar/filtrar en EF. Se reemplazaron por proyecciones con miembros inicializados, conservando SUM, filtros y páginas en SQL. La suite financiera corregida aprobó sus 14 pruebas iniciales. Se añadieron después dos escenarios adicionales antes de la regresión completa. Un diagnóstico aislado se omitió por falta de variable opt-in; se repitió con SQL habilitado. Ese intento no se considera validación SQL satisfactoria.

Resultados finales de compilación y regresión:

| Verificación | Resultado |
| --- | --- |
| Compilación Release de la solución | Correcta, cero advertencias y errores |
| Unitarias backend | 71 aprobadas (58 anteriores y 13 nuevas) |
| Integración backend con SQL Server real | 96 aprobadas (80 anteriores y 16 nuevas), cero fallos/omisiones |
| Total backend | 167 aprobadas, incluidas las 138 de regresión existentes |
| Frontend | 93 aprobadas en nueve archivos; frontend intacto |
| Modelo EF | Test de persistencia HasPendingModelChanges correcto; sin cambios pendientes |

Los TRX de la ejecución completa llevan prefijo `phase06a-full` y permanecen bajo TestResults ignorado. La prueba inicial de consultas y sus fallos no sustituyen estos resultados finales. Se verificó además que las configuraciones EF, migraciones, snapshot, archivos de dependencias y todo el frontend no tienen diferencias respecto de dev. SDK instalado 10.0.400, Node 24.19.0 y npm 11.17.0; se conservaron todos los paquetes existentes.

## Archivos afectados

- Application/Finance: DTO estrictos, consultas, respuestas, contratos de persistencia y casos de uso FinancialManagement.
- Infrastructure/Finance: transacción/unidad de trabajo, categorías y consultas SQL; registro en DependencyInjection. Se actualiza únicamente el comentario de OperationalTransactions para incluir escritores financieros.
- Api/Finance y Program: rutas, cookies/CSRF/políticas existentes, composición y OpenAPI.
- Domain: ExpenseCategory.Update/Activate y FinancialRecord.RecordLedgerChange; sin EF/Identity ni campos nuevos.
- UnitTests/FinancialTests e IntegrationTests/FinancialTests.
- docs/api/financial-contracts.md, docs/finance/business-rules.md y este informe; actualización de reglas/decisiones y referencia de concurrencia existentes.

Sin cambios en configuraciones EF, esquema, snapshot, migraciones, dependencias, credenciales ni datos reales. Las fixtures aplican las migraciones existentes solamente a sus bases temporales y las retiran al terminar. El test existente de persistencia verifica HasPendingModelChanges.

## Políticas provisionales y límites

Se conservan en [reglas](business-rules.md): anticipos antes de confirmar e ingresos adicionales directos de servicios pendientes de validación; no se habilitan ingresos directos ambiguos. Se usan cobros de cuentas confirmadas e ingresos independientes. Cuentas por cobrar activas no se anulan manualmente, tampoco tras completar el viaje. Categorías sin unicidad de nombre ni rowversion. Las cuentas anuladas conservan el neto nominal histórico, excluido de obligaciones exigibles. Sin idempotency key de altas independientes ni garantía ante SQL externo que eluda el bloqueo. Los controles nativos de React y los problemas secundarios de solicitudes canceladas no se modificaron.

Estado al terminar la implementación: rama de implementación, cambios sin stage sobre la base indicada; sin integración/publicación hasta recibir la autorización de cierre.

## Cierre autorizado — 5 de diciembre de 2026

Se revisaron los 18 archivos del diff completo y los nuevos, incluidos los 22 endpoints, contratos estrictos y pruebas. Se confirma el alcance exclusivo de Fase 06A: saldos sobre movimientos vigentes, monedas separadas, prevención transaccional de sobrepagos, asociaciones canónicas, anulaciones con motivo, permisos y auditoría atómica. Un cobro/pago produce un único movimiento; confirmar servicios y crear obligaciones no producen ingresos/gastos automáticos. Categorías y finanzas adquieren SurenosTours.Operations antes de leer y validar, compartido con transporte/catálogos.

Antes del commit se ejecutaron nuevamente compilación Release y las 167 pruebas backend: 71 unitarias y 96 de integración con SQL Server real, todas aprobadas y sin omisiones. Compilación con cero errores/advertencias. Los TRX llevan prefijo `phase06a-close`. Las 93 pruebas frontend también pasan. La prueba de persistencia confirma las dos migraciones existentes aplicadas en la fixture, ninguna pendiente y HasPendingModelChanges=false.

Se comprobaron sin diferencias respecto de dev: todo el frontend, configuraciones EF, esquema, snapshot, migraciones, archivos de dependencias/proyectos y herramientas de base de datos. `git diff --check` y el escaneo de secretos/archivos locales resultaron correctos. No hay credenciales, cadenas con contraseña, dependencias descargadas, compilaciones ni resultados de pruebas en el conjunto versionable. Las fixtures se crean con GUID y se retiran; no se modificaron datos reales.

La actualización de origin confirmó dev local/remoto en `8e9e17021cbe0ad8aefa29d04d86f87658a4f492`, sin divergencias, y la rama financiera todavía sin publicar. main local/remoto permanece en `7d9b81d66f3bce7a0d41db59635b11e18ce2a24e`. Solo existe este worktree y no se identificó trabajo concurrente. No se implementaron funcionalidades adicionales durante el cierre. Se conservan íntegramente las políticas provisionales sobre anticipos previos a confirmar e ingresos adicionales directamente asociados a servicios.

Procedimiento autorizado: commit `feat: implement financial management backend`, publicación de feature/financial-management con seguimiento, avance de dev únicamente mediante fast-forward si origin continúa en la base esperada, verificaciones finales sobre dev y publicación sin force push. Ante cambios remotos inesperados se detiene la integración, sin sobrescribirlos. El hash efectivo y el estado final se entregan en el resumen de cierre y se verifican mediante `git log -1`, `git branch -vv`, `git status` y las referencias de origin. No se integra en main, se eliminan ramas ni se despliega.
