# Documentación técnica

Sistema privado de LOS SUREÑOS TOURS, independiente de la web pública.

## Arquitectura

- Domain: entidades y reglas locales, sin dependencias de otras capas ni de EF/Identity.
- Application: referencia Domain; reservado para los futuros casos de uso transaccionales.
- Infrastructure: referencia Application; configura EF Core SQL Server e Identity.
- Api: referencia Application e Infrastructure; punto de composición. Solo health y OpenAPI, sin CRUD ni login.
- UnitTests: reglas de Domain.
- IntegrationTests: regresión API, metadatos EF y restricciones en SQL Server real.

IdentityCore se registra con roles y stores, sin middleware de autenticación, cookies, JWT, endpoints ni usuarios sembrados. ApplicationUser pertenece a Infrastructure; Domain solo utiliza identificadores de usuario.

## Fase 02 — base de datos

- [Diccionario de datos](database/data-dictionary.md): generado desde el modelo real, con Identity.
- [Modelo entidad-relación](database/entity-relationship.md): Mermaid generado desde las 42 FK efectivas.
- [Reglas implementadas y pendientes](database/business-rules.md).
- [Decisiones técnicas y validaciones pendientes](database/pending-decisions.md).
- [Informe de la fase](database/phase-02-report.md).
- [Configuración y pruebas de base de datos](../database/README.md).

El informe initialization.md conserva el estado histórico de la inicialización técnica anterior; no describe el modelo de la Fase 02.

No se agregan CQRS, MediatR, repositorios genéricos, contabilidad avanzada ni interfaces funcionales.
