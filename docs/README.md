# Documentación técnica

Sistema privado de LOS SUREÑOS TOURS, independiente de la web pública.

## Arquitectura

- Domain: entidades y reglas locales, sin dependencias de otras capas ni de EF/Identity.
- Application: referencia Domain; contratos y validación de seguridad. Casos de negocio transaccionales pendientes.
- Infrastructure: referencia Application; configura EF Core SQL Server e Identity.
- Api: referencia Application e Infrastructure; composición, health, OpenAPI y endpoints de autenticación/usuarios. Sin módulos de negocio.
- UnitTests: reglas de Domain.
- IntegrationTests: regresión API, metadatos EF y restricciones en SQL Server real.

IdentityCore se registra con roles, stores, SignInManager y cookies HttpOnly. ApplicationUser pertenece a Infrastructure; Domain solo utiliza identificadores de usuario. No hay JWT, registro público ni usuarios sembrados. El bootstrap es explícito.

## Fase 02 — base de datos

- [Diccionario de datos](database/data-dictionary.md): generado desde el modelo real, con Identity.
- [Modelo entidad-relación](database/entity-relationship.md): Mermaid generado desde las 42 FK efectivas.
- [Reglas implementadas y pendientes](database/business-rules.md).
- [Decisiones técnicas y validaciones pendientes](database/pending-decisions.md).
- [Informe de la fase](database/phase-02-report.md).
- [Configuración y pruebas de base de datos](../database/README.md).

El informe initialization.md conserva el estado histórico de la inicialización técnica anterior; no describe el modelo de la Fase 02.

No se agregan CQRS, MediatR, repositorios genéricos, contabilidad avanzada ni interfaces funcionales.

## Fase 03 — seguridad

- [Autenticación y CSRF](security/authentication.md).
- [Autorización y bootstrap](security/authorization.md).
- [Contratos de API](api/auth-contracts.md).
- [Informe de Fase 03](authentication/phase-03-report.md).

Los informes anteriores conservan el estado histórico de sus respectivas fases. El diccionario y el diagrama reflejan el modelo actual, incluido el índice único de correo de la migración nueva UniqueUserEmail.

## Fase 07 — dashboard y reportes

- [Contratos del dashboard](api/dashboard-contracts.md).
- [Contratos de reportes](api/reports-contracts.md).
- [Informe de Fase 07](reporting/phase-07-report.md).
- [Evidencias](evidence/dashboard-reports/README.md).

## Producción y demostración

- [Despliegue, configuración, SQL Server, bootstrap y recuperación](deployment/README.md).
- [Entorno sintético independiente y guion de presentación](deployment/demonstration.md).
- [Informe de pruebas, validación HTTPS y limitaciones](deployment/readiness-report.md).
