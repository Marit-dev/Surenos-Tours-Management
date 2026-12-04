# Informe de Fase 05A — Backend de servicios de transporte

Fecha: 4 de diciembre de 2026. Implementación en feature/transport-services, creada desde dev actualizada en bfd4956120b826bf951754bd02024c045131e92a, con Fase 04C integrada. El árbol estaba limpio al iniciar. Se consultó origin antes de crear la rama; dev y origin/dev coincidían. La implementación se entregó inicialmente sin commit; el cierre posterior autoriza su publicación e integración en dev. Sin despliegues.

## Resultado implementado

- Nueve endpoints autenticados para listado/detalle, registro, edición/asignación Pending, disponibilidad, confirmación, cancelación e inicio/finalización de trayectos. Contratos específicos, paginación/filtros en SQL, DTOs sin entidades EF ni saldos financieros supuestos.
- TransportService, ServiceLeg y AccountReceivable reutilizados. Itinerario actual exacto de ida/ida y vuelta, validación de lugares/intervalos/retorno, pasajeros, decimal(18,2) y DOP/USD. DateTimeOffset con zona explícita, almacenamiento/salida UTC y presentación prevista America/Santo_Domingo.
- Código SRV- más 26 hexadecimales aleatorios, normalizado a mayúsculas y protegido por UNIQUE. Sin secuencias COUNT/MAX + 1.
- Reservas de recursos, capacidad y actividad revalidadas al guardar/confirmar. Intervalos semiabiertos; consecutivos permitidos; historial Completed/Cancelled no reserva. PUT completo permite asignación/desasignación antes de confirmar.
- Máquina de estados del agregado: confirmación, comienzo de ida, finalización de ida, regreso ordenado y finalización total. Sin CRUD genérico de estados ni reactivación de cancelados. Repeticiones reconocidas no duplican efectos.
- Una cuenta por cobrar con importe/moneda del servicio y vencimiento opcional, creada junto con confirmación y auditoría en la misma transacción. Ningún ingreso/cobro automático.
- Cancelación con motivo y control de actividad financiera por ambos caminos canónicos de asociación. Confirmed requiere Administrator y cuenta consistente sin cobros u otras obligaciones/movimientos vigentes; anulación de cuenta y cancelación de servicio/trayectos atómicas. InProgress/Completed bloqueados. Sin devoluciones ni anulación automática de movimientos.
- Auditoría de creación, edición, asignaciones, confirmación, progreso/finalización, cancelación y creación/anulación de cuenta. Actor de sesión; sin payloads personales salvo motivo de cancelación obligatorio y acotado.

Referencias completas: [contratos REST y JSON](../api/services-contracts.md), [máquina de estados y políticas](service-lifecycle.md), [disponibilidad y concurrencia](availability-and-concurrency.md).

## Arquitectura y concurrencia

Application contiene DTO, validación, casos de uso e interfaces específicas de repositorio/unidad de trabajo. Infrastructure implementa consultas SQL, materialización y transacción. Api compone y autoriza con ManageOperations, cookies/CSRF existentes, privilegio de Administrator tomado de la sesión y conversión de instantes con offset explícito. Domain mantiene métodos y reglas locales, sin EF Core, Identity ni nuevas dependencias.

Serializable más un applock exclusivo Transaction de SQL Server, SurenosTours.Operations, coordina todas las mutaciones operativas y de los tres catálogos. Se adquiere antes de leer entidades operativas; se limpian las cargas previas del middleware. Se protege creación frente a desactivación, asignaciones incompatibles, cambios de capacidad y doble confirmación/cuenta. Catálogos mantiene sus contratos, con el nuevo conflicto vehicle_capacity_in_use para capacidad insuficiente de reservas abiertas. Se cierra expresamente la coordinación pendiente de Fase 04B.

RowVersion existente del servicio en base64 obligatorio en edición/transiciones; se toca también al cambiar trayectos. No se presenta un índice o rowversion como exclusión suficiente de intervalos. Timeout de bloqueo de diez segundos; fallos SQL/interbloqueos producen 503 genérico. No se reintentan escrituras automáticamente. Código, orden de adquisición, aislamiento, límites y reintentos se documentan en la referencia de concurrencia.

## Esquema e historial

No se modifica ninguna configuración EF, snapshot, migración, tabla o índice. No se aplica una migración a SurenosToursManagementDev. La comprobación real de modelo y restricciones está incluida en las pruebas SQL existentes y aprobada. El CLI confirmó también: «No changes have been made to the model since the last migration», usando Infrastructure como proyecto y startup con su factory de diseño existente.

El primer intento del CLI usó Api como startup y señaló que ese proyecto no referencia EF Design; se corrigió el comando, sin añadir dependencias. No fue un cambio pendiente del modelo. No se regeneran diccionario o diagrama porque el esquema permanece idéntico.

Cambiar un borrador RoundTrip a OneWay conserva la fila Return como Cancelled en historicalLegs. Volver a RoundTrip puede reutilizarla. No se elimina ningún servicio/trayecto ni relación histórica. Esta política no almacena todas las versiones anteriores de datos editados de un borrador; la auditoría registra la operación, sin copiar payloads personales.

## Validación ejecutada

| Comprobación final | Resultado |
| --- | --- |
| Compilación Release de solución | Aprobada; cero errores y advertencias |
| UnitTests | 58 aprobadas; 41 existentes y 17 nuevas |
| IntegrationTests con SQL Server real | 80 aprobadas; 65 existentes y 15 nuevas |
| Total backend | 138 aprobadas, cero fallidas y cero omitidas |
| Frontend existente | 43 aprobadas; sin cambios de fuente o dependencias |
| TypeScript, lint y build frontend | Aprobados |
| Modelo EF frente a última migración | Sin cambios pendientes |
| Frontend, migraciones/snapshot y dependencias | Sin diferencias respecto de dev |
| Revisión de secretos y archivos locales | Sin coincidencias en los archivos de entrega |

Se usaron bases nuevas con GUID y conexión opt-in a master de SQL Server Express mediante autenticación integrada, sustituyendo toda la configuración DbContext de la API de pruebas. Las fixtures eliminan exclusivamente sus bases generadas. Credenciales de cuentas sintéticas se generan aleatoriamente en memoria, nunca se versionan. No se utilizaron registros, contraseñas ni conexiones de la base de desarrollo permanente para las pruebas.

Comando backend desde la raíz, con una conexión de pruebas integrada suministrada externamente:

```powershell
dotnet build SurenosTours.sln -c Release --no-restore
# SURENOS_TEST_SQLSERVER debe apuntar explícitamente a master, no a una base de negocio.
dotnet test SurenosTours.sln -c Release --no-build --logger 'trx;LogFilePrefix=phase05a-final'
```

Los TRX quedan ignorados en TestResults. Frontend: npm run test, typecheck, lint y build desde frontend. El CLI de modelo usa dotnet ef migrations has-pending-model-changes --project backend/src/SurenosTours.Infrastructure --startup-project backend/src/SurenosTours.Infrastructure --configuration Release --no-build, con configuración externa; no aplica migraciones.

### Cobertura nueva

Unitarias: ciclo OneWay/RoundTrip, orden de regreso, estados ilegales, cancelación y retención de trayectos, itinerarios incompletos/duplicados/horarios/lugares incorrectos, precisión monetaria, offset explícito, versión y asignación incompleta.

Integración HTTP y SQL real: ambos roles; confirmación/finalización de ida y vuelta; cuenta/importe/moneda DOP y USD/vencimiento; ausencia de ingresos; validaciones e IDs inválidos; recursos inactivos/capacidad; conflictos independientes de conductor y vehículo; intervalos consecutivos; autoexclusión al editar y consulta orientativa; reservas y PUT de asignación concurrentes; confirmaciones concurrentes con una cuenta y un evento; creación/asignación frente a desactivación de los tres catálogos; reducción concurrente de capacidad; códigos concurrentes; versiones obsoletas; edición de tipo con historial; restricciones tras confirmar; cancelación y privilegios; cobros/ingresos/gastos/cuentas por pagar con vínculos directos y mediante cuenta; rollback ante fallo de auditoría o inserción de cuenta; repeticiones sin efectos duplicados; paginación, filtros y fechas; sesión/CSRF y OpenAPI. La suite completa conserva regresión de autenticación, catálogos y restricciones relacionales.

Durante la primera ejecución dirigida se aprobaron las 17 unitarias nuevas y 11 de 13 pruebas SQL nuevas; dos fallaron al comprobar los nombres de auditoría de confirmación/cancelación por precedencia de una expresión switch. Se corrigió el mapeo explícito. La siguiente suite completa aprobó 136 pruebas; se agregaron dos comprobaciones relacionales adicionales (138 finales), todas aprobadas. No quedan errores de esa ejecución pendientes ni se omiten sus pruebas. Una advertencia inicial de interpolación SQL en una fixture de fallo se eliminó usando comandos constantes de una lista cerrada.

## Archivos

Modificados (8): README.md; backend/src/SurenosTours.Api/Program.cs; backend/src/SurenosTours.Domain/Entities/TransportService.cs y ServiceLeg.cs; backend/src/SurenosTours.Infrastructure/DependencyInjection.cs y Administration/CatalogRepository.cs; docs/database/business-rules.md y pending-decisions.md.

Nuevos (11): backend/src/SurenosTours.Application/Transport/ServiceContracts.cs y TransportServices.cs; backend/src/SurenosTours.Infrastructure/Transport/ServiceRepository.cs; backend/src/SurenosTours.Infrastructure/Persistence/OperationalTransactions.cs; backend/src/SurenosTours.Api/Transport/ServiceEndpoints.cs; backend/tests/SurenosTours.UnitTests/TransportServiceTests.cs; backend/tests/SurenosTours.IntegrationTests/TransportTests.cs; docs/api/services-contracts.md; docs/transport/service-lifecycle.md, availability-and-concurrency.md y este informe.

## Decisiones provisionales y límites

No se implementan reasignaciones después de confirmar, cobros/pagos completos, sobrepagos, reembolsos, conversiones de moneda, facturación fiscal, GPS o gestión avanzada de flota. La Fase 05B debe consumir los contratos y aportar rowVersion; no hay cambios frontend en esta entrega.

Requieren validación con el propietario el formato de código, consecutivos sin margen, cancelación Confirmed restringida al Administrator, bloqueo de cancelación iniciada y edición/reasignación posterior a confirmar. No se presentan como reglas empresariales confirmadas.

El bloqueo global reduce paralelismo; protege escritores de esta API, no SQL externo. Los futuros módulos financieros deben integrarse en su protocolo. Las lecturas son orientativas, sin promesa de snapshot multiconsulta. Las proyecciones paginadas hacen consultas adicionales acotadas por servicio; se documenta su posible optimización si crece el volumen. No hay idempotency key de creación: una desconexión después del commit requiere consultar antes de reintentar.

## Estado de Git al entregar la implementación, antes del cierre

HEAD permanece bfd4956120b826bf951754bd02024c045131e92a; rama activa feature/transport-services, sin rama de seguimiento remoto. dev y origin/dev permanecen en la base Fase 04C; main permanece en 7d9b81d66f3bce7a0d41db59635b11e18ce2a24e. Los cambios de esta fase quedan sin commit y sin staging, exclusivamente en los 19 archivos inventariados. No se publican ramas ni se integra en dev/main. git diff --check satisfactorio. Sin nuevas dependencias ni artefactos locales versionados.

## Revisión del cierre autorizado

Se inspeccionaron nuevamente Git, referencias de origin y el diff completo, incluidos los once archivos inicialmente sin seguimiento. Los diecinueve archivos corresponden al alcance de Fase 05A. No se modificó código funcional durante este cierre. Frontend, configuraciones EF, snapshot, migraciones y dependencias permanecen idénticos a dev. La revisión de secretos y archivos locales no produjo coincidencias; git diff --check satisfactorio.

Se revisaron máquina de estados, confirmación/cuenta/auditoría atómicas, ausencia de ingresos automáticos, bloqueo compartido y coordinación con catálogos, capacidad/disponibilidad, rowVersion, repeticiones de transiciones y cancelación con permisos. No se identificaron problemas críticos en el alcance implementado. Las políticas provisionales y límites anteriores se conservan expresamente.

Se repitieron en feature/transport-services la compilación Release (cero errores/advertencias), 58 pruebas unitarias y 80 de integración con SQL Server real, todas aprobadas, cero fallidas y cero omitidas. También se repitieron las 43 pruebas frontend, TypeScript, lint y build, todos satisfactorios. El CLI de EF Core confirmó otra vez que no hay cambios del modelo desde la última migración, sin aplicar migraciones ni usar datos de desarrollo. Resultados del cierre en TRX phase05a-close, ignorados por Git.

**Los futuros módulos financieros deberán coordinar sus escrituras con SurenosTours.Operations**, incluyendo las lecturas de validación y el orden de adquisición. Sin esa integración no se podrá atribuir al protocolo actual una garantía contra cobros o anulaciones implementados por fuera de él. La documentación de concurrencia destaca este requisito.

La referencia de publicación se identifica con el mensaje `feat: implement transport services backend`, sobre la base bfd4956120b826bf951754bd02024c045131e92a. El cierre exige publicar feature/transport-services con seguimiento, integrarla en dev solo mediante avance rápido, repetir verificaciones sobre dev y publicarla mediante push normal. Cualquier avance remoto inesperado debe detener la integración, sin reescritura ni force push. main se conserva en 7d9b81d66f3bce7a0d41db59635b11e18ce2a24e; no se eliminan ramas.

El resultado entregado al finalizar incluye el hash definitivo, resultados repetidos sobre dev, referencias remotas verificadas, rama activa y estado limpio del árbol. Esta sección sustituye el estado previo de entrega para el cierre, conservándolo como trazabilidad histórica.
