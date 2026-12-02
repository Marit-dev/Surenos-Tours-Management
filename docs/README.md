# Documentación

Espacio para decisiones arquitectónicas, convenciones y documentación técnica del sistema privado de LOS SUREÑOS TOURS, independiente de la web pública.

Dependencias de proyectos:

- Domain: ninguna.
- Application: Domain.
- Infrastructure: Application (Domain transitivo). Implementará las abstracciones que necesiten los futuros casos de uso.
- Api: Application e Infrastructure; punto de composición.
- UnitTests: Application (Domain transitivo).
- IntegrationTests: Api.

No se agregan CQRS, MediatR, repositorios genéricos, entidades definitivas, autenticación ni módulos de negocio. Identity está disponible como paquete de Infrastructure sin registrar servicios, usuarios, tablas o endpoints. El contexto hereda de DbContext; su integración con Identity se decidirá con la autenticación.

Health check verifica únicamente la respuesta de la API, sin SQL Server. OpenAPI solo se expone en Development. No hay CORS abierto ni llamadas frontend/API todavía. La autorización y las condiciones de despliegue privado se implementarán antes de publicar el sistema.

