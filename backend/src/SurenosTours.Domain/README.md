# Domain

Modelo independiente de EF Core, Identity y otras capas. Entidades en Entities, enumeraciones en Enums y validaciones comunes en Common.

Incluye clientes particulares, recursos propios, servicios y trayectos, cuentas, movimientos y eventos de auditoría. Constructores y métodos protegen reglas locales. Confirmación, sobrepagos, cancelaciones coordinadas y conflictos de asignación se implementarán transaccionalmente en Application.

Fuentes de reglas y límites: docs/database/business-rules.md y pending-decisions.md.
