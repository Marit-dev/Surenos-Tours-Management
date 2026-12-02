using System.Security.Claims;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Mvc;
using SurenosTours.Application.Security;

namespace SurenosTours.Api.Security;

internal static class SecurityEndpoints
{
    private static Guid Actor(HttpContext context) => Guid.Parse(context.User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    public static void MapSecurityEndpoints(this WebApplication app)
    {
        var api = app.MapGroup("/api").RequireAuthorization().AddEndpointFilter<CsrfFilter>();
        var auth = api.MapGroup("/auth").WithTags("Authentication");
        auth.MapGet("/csrf", (HttpContext context, IAntiforgery antiforgery) =>
        {
            var token = antiforgery.GetAndStoreTokens(context);
            return Results.Ok(new CsrfResponse(token.RequestToken!, ApiSecurityConfiguration.CsrfHeader));
        }).AllowAnonymous().Produces<CsrfResponse>().WithSummary("Obtener un token CSRF para la identidad actual.")
            .WithDescription("Conservar cookies y enviar el token en X-CSRF-TOKEN. Renovar después de iniciar/cerrar sesión.");

        auth.MapPost("/login", async (LoginRequest request, IAccountAccess access, CancellationToken ct) =>
            ApiResults.From(await access.LoginAsync(request, ct)))
            .AllowAnonymous().RequireRateLimiting(ApiSecurityConfiguration.LoginLimiter)
            .Produces<UserResponse>().ProducesProblem(400).ProducesProblem(401).ProducesProblem(403).ProducesProblem(429)
            .WithSummary("Iniciar sesión mediante correo y contraseña.")
            .WithDescription("Requiere cookie CSRF y encabezado X-CSRF-TOKEN; emite cookie HttpOnly. Sin registro público ni tokens de sesión en JSON.");

        auth.MapPost("/logout", async (HttpContext context, IAccountAccess access, CancellationToken ct) =>
            ApiResults.From(await access.LogoutAsync(Actor(context), ct), noContent: true))
            .Produces(204).ProducesProblem(401).ProducesProblem(403)
            .WithSummary("Cerrar e invalidar todas las sesiones del usuario.")
            .WithDescription("Requiere cookie de sesión, cookie CSRF y X-CSRF-TOKEN.");

        auth.MapGet("/me", async (HttpContext context, IAccountAccess access, CancellationToken ct) =>
            ApiResults.From(await access.GetCurrentUserAsync(Actor(context), ct)))
            .Produces<UserResponse>().ProducesProblem(401).WithSummary("Consultar el usuario autenticado.");

        auth.MapPost("/change-password", async (HttpContext context, ChangePasswordRequest request, IAccountAccess access, CancellationToken ct) =>
            ApiResults.From(await access.ChangePasswordAsync(Actor(context), request, ct), noContent: true))
            .Produces(204).ProducesProblem(400).ProducesProblem(401).ProducesProblem(403)
            .WithSummary("Cambiar contraseña y cerrar todas las sesiones.")
            .WithDescription("Requiere contraseña actual, cookie CSRF y X-CSRF-TOKEN; será necesario iniciar sesión nuevamente.");

        var users = api.MapGroup("/users").WithTags("User administration").RequireAuthorization(SecurityPolicies.ManageUsers);
        users.MapGet("/", async (int? page, int? pageSize, string? search, bool? isActive, IUserAdministration administration, CancellationToken ct) =>
            ApiResults.From(await administration.ListAsync(page ?? 1, pageSize ?? 20, ct, search, isActive)))
            .Produces<UserPage>().ProducesProblem(400).ProducesProblem(401).ProducesProblem(403).WithSummary("Listar usuarios con paginación.");
        users.MapGet("/{id:guid}", async (Guid id, IUserAdministration administration, CancellationToken ct) =>
            ApiResults.From(await administration.GetAsync(id, ct)))
            .Produces<UserResponse>().ProducesProblem(401).ProducesProblem(403).ProducesProblem(404).WithSummary("Consultar un usuario.");

        users.MapPost("/", async (HttpContext context, CreateUserRequest request, IUserAdministration administration, CancellationToken ct) =>
        {
            var result = await administration.CreateAsync(Actor(context), request, ct);
            return ApiResults.From(result, location: result.Value is null ? null : $"/api/users/{result.Value.Id}");
        }).Produces<UserResponse>(201).ProducesProblem(400).ProducesProblem(401).ProducesProblem(403).ProducesProblem(409)
            .WithSummary("Crear un usuario y asignar un rol.").WithDescription("Solo Administrator. Requiere X-CSRF-TOKEN.");

        users.MapPut("/{id:guid}", async (HttpContext context, Guid id, UpdateUserRequest request, IUserAdministration administration, CancellationToken ct) =>
            ApiResults.From(await administration.UpdateAsync(Actor(context), id, request, ct)))
            .Produces<UserResponse>().ProducesProblem(400).ProducesProblem(401).ProducesProblem(403).ProducesProblem(404).ProducesProblem(409)
            .WithSummary("Actualizar correo y nombre visible; revocar sesiones.").WithDescription("Solo Administrator. Requiere X-CSRF-TOKEN.");

        users.MapPatch("/{id:guid}/status", async (HttpContext context, Guid id, UserStatusRequest request, IUserAdministration administration, CancellationToken ct) =>
            ApiResults.From(await administration.SetStatusAsync(Actor(context), id, request, ct), noContent: true))
            .Produces(204).ProducesProblem(400).ProducesProblem(401).ProducesProblem(403).ProducesProblem(404).ProducesProblem(409)
            .WithSummary("Activar o desactivar; proteger al último administrador activo.").WithDescription("Solo Administrator. Requiere X-CSRF-TOKEN.");

        users.MapPatch("/{id:guid}/role", async (HttpContext context, Guid id, UserRoleRequest request, IUserAdministration administration, CancellationToken ct) =>
            ApiResults.From(await administration.SetRoleAsync(Actor(context), id, request, ct), noContent: true))
            .Produces(204).ProducesProblem(400).ProducesProblem(401).ProducesProblem(403).ProducesProblem(404).ProducesProblem(409)
            .WithSummary("Modificar el rol y revocar sesiones.").WithDescription("Solo Administrator. Requiere X-CSRF-TOKEN.");

        users.MapPost("/{id:guid}/reset-password", async (HttpContext context, Guid id, ResetPasswordRequest request, IUserAdministration administration, CancellationToken ct) =>
            ApiResults.From(await administration.ResetPasswordAsync(Actor(context), id, request, ct), noContent: true))
            .Produces(204).ProducesProblem(400).ProducesProblem(401).ProducesProblem(403).ProducesProblem(404).ProducesProblem(409)
            .WithSummary("Restablecer contraseña administrativamente y revocar sesiones.")
            .WithDescription("Solo Administrator con cookie y X-CSRF-TOKEN. El token de Identity se genera y consume internamente, nunca se devuelve.");
    }

    public sealed record CsrfResponse(string Token, string HeaderName);
}
