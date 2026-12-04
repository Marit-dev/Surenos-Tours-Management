using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using SurenosTours.Api.Security;
using SurenosTours.Application.Administration;
using SurenosTours.Application.Security;

namespace SurenosTours.Api.Administration;

internal static class CatalogEndpoints
{
    private static Guid Actor(HttpContext context) => Guid.Parse(context.User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    public static void MapCatalogEndpoints(this WebApplication app)
    {
        {
            var group = app.MapGroup("/api/customers").WithTags("customers")
                .RequireAuthorization(SecurityPolicies.ManageAdministration).AddEndpointFilter<CsrfFilter>();
            Responses<CatalogPage<CustomerResponse>>(group.MapGet("", async (int? page, int? pageSize, string? search, bool? isActive, [FromServices] CustomerCatalog service, CancellationToken ct) =>
                ApiResults.From(await service.ListAsync(new(page ?? 1, pageSize ?? 20, search, isActive), ct))))
                .WithSummary("Listar customers con búsqueda literal, estado y paginación en servidor.")
                .WithDescription("search hasta 254 caracteres; isActive opcional; page 1..100000; pageSize 1..100. El total corresponde a los filtros.");
            Responses<CustomerResponse>(group.MapGet("/{id:guid}", async (Guid id, [FromServices] CustomerCatalog service, CancellationToken ct) =>
                ApiResults.From(await service.GetAsync(id, ct))))
                .WithSummary("Consultar un registro de customers.");
            Responses<CustomerResponse>(group.MapPost("", async (CustomerRequest request, HttpContext context, [FromServices] CustomerCatalog service, CancellationToken ct) =>
            {
                var result = await service.CreateAsync(request, Actor(context), ct);
                return ApiResults.From(result, location: result.Value is null ? null : $"/api/customers/{result.Value.Id}");
            }), 201).WithSummary("Crear un registro de customers y su auditoría atómicamente.");
            Responses<CustomerResponse>(group.MapPut("/{id:guid}", async (Guid id, CustomerRequest request, HttpContext context, [FromServices] CustomerCatalog service, CancellationToken ct) =>
                ApiResults.From(await service.UpdateAsync(id, request, Actor(context), ct))))
                .WithSummary("Actualizar los datos de customers conservando estado e historial.");
            Responses<CustomerResponse>(group.MapPatch("/{id:guid}/status", async (Guid id, CatalogStatusRequest request, HttpContext context, [FromServices] CustomerCatalog service, CancellationToken ct) =>
                ApiResults.From(await service.SetStatusAsync(id, request, Actor(context), ct))))
                .WithSummary("Activar o desactivar lógicamente un registro de customers.")
                .WithDescription("isActive es obligatorio. La desactivación con operaciones abiertas devuelve 409 catalog_in_use. No existe DELETE.");
        }
        {
            var group = app.MapGroup("/api/drivers").WithTags("drivers")
                .RequireAuthorization(SecurityPolicies.ManageAdministration).AddEndpointFilter<CsrfFilter>();
            Responses<CatalogPage<DriverResponse>>(group.MapGet("", async (int? page, int? pageSize, string? search, bool? isActive, [FromServices] DriverCatalog service, CancellationToken ct) =>
                ApiResults.From(await service.ListAsync(new(page ?? 1, pageSize ?? 20, search, isActive), ct))))
                .WithSummary("Listar drivers con búsqueda literal, estado y paginación en servidor.")
                .WithDescription("search hasta 254 caracteres; isActive opcional; page 1..100000; pageSize 1..100. El total corresponde a los filtros.");
            Responses<DriverResponse>(group.MapGet("/{id:guid}", async (Guid id, [FromServices] DriverCatalog service, CancellationToken ct) =>
                ApiResults.From(await service.GetAsync(id, ct))))
                .WithSummary("Consultar un registro de drivers.");
            Responses<DriverResponse>(group.MapPost("", async (DriverRequest request, HttpContext context, [FromServices] DriverCatalog service, CancellationToken ct) =>
            {
                var result = await service.CreateAsync(request, Actor(context), ct);
                return ApiResults.From(result, location: result.Value is null ? null : $"/api/drivers/{result.Value.Id}");
            }), 201).WithSummary("Crear un registro de drivers y su auditoría atómicamente.");
            Responses<DriverResponse>(group.MapPut("/{id:guid}", async (Guid id, DriverRequest request, HttpContext context, [FromServices] DriverCatalog service, CancellationToken ct) =>
                ApiResults.From(await service.UpdateAsync(id, request, Actor(context), ct))))
                .WithSummary("Actualizar los datos de drivers conservando estado e historial.");
            Responses<DriverResponse>(group.MapPatch("/{id:guid}/status", async (Guid id, CatalogStatusRequest request, HttpContext context, [FromServices] DriverCatalog service, CancellationToken ct) =>
                ApiResults.From(await service.SetStatusAsync(id, request, Actor(context), ct))))
                .WithSummary("Activar o desactivar lógicamente un registro de drivers.")
                .WithDescription("isActive es obligatorio. La desactivación con operaciones abiertas devuelve 409 catalog_in_use. No existe DELETE.");
        }
        {
            var group = app.MapGroup("/api/vehicles").WithTags("vehicles")
                .RequireAuthorization(SecurityPolicies.ManageAdministration).AddEndpointFilter<CsrfFilter>();
            Responses<CatalogPage<VehicleResponse>>(group.MapGet("", async (int? page, int? pageSize, string? search, bool? isActive, [FromServices] VehicleCatalog service, CancellationToken ct) =>
                ApiResults.From(await service.ListAsync(new(page ?? 1, pageSize ?? 20, search, isActive), ct))))
                .WithSummary("Listar vehicles con búsqueda literal, estado y paginación en servidor.")
                .WithDescription("search hasta 254 caracteres; isActive opcional; page 1..100000; pageSize 1..100. El total corresponde a los filtros.");
            Responses<VehicleResponse>(group.MapGet("/{id:guid}", async (Guid id, [FromServices] VehicleCatalog service, CancellationToken ct) =>
                ApiResults.From(await service.GetAsync(id, ct))))
                .WithSummary("Consultar un registro de vehicles.");
            Responses<VehicleResponse>(group.MapPost("", async (VehicleRequest request, HttpContext context, [FromServices] VehicleCatalog service, CancellationToken ct) =>
            {
                var result = await service.CreateAsync(request, Actor(context), ct);
                return ApiResults.From(result, location: result.Value is null ? null : $"/api/vehicles/{result.Value.Id}");
            }), 201).WithSummary("Crear un registro de vehicles y su auditoría atómicamente.");
            Responses<VehicleResponse>(group.MapPut("/{id:guid}", async (Guid id, VehicleRequest request, HttpContext context, [FromServices] VehicleCatalog service, CancellationToken ct) =>
                ApiResults.From(await service.UpdateAsync(id, request, Actor(context), ct))))
                .WithSummary("Actualizar los datos de vehicles conservando estado e historial.");
            Responses<VehicleResponse>(group.MapPatch("/{id:guid}/status", async (Guid id, CatalogStatusRequest request, HttpContext context, [FromServices] VehicleCatalog service, CancellationToken ct) =>
                ApiResults.From(await service.SetStatusAsync(id, request, Actor(context), ct))))
                .WithSummary("Activar o desactivar lógicamente un registro de vehicles.")
                .WithDescription("isActive es obligatorio. La desactivación con operaciones abiertas devuelve 409 catalog_in_use. No existe DELETE.");
        }
    }

    private static RouteHandlerBuilder Responses<T>(RouteHandlerBuilder endpoint, int success = 200) => endpoint
        .Produces<T>(success).ProducesProblem(400).ProducesProblem(401).ProducesProblem(403)
        .ProducesProblem(404).ProducesProblem(409).ProducesProblem(503);
}
