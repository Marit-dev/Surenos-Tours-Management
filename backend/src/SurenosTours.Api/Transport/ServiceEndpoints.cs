using System.Security.Claims;
using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Mvc;
using SurenosTours.Api.Security;
using SurenosTours.Application.Security;
using SurenosTours.Application.Transport;
using SurenosTours.Domain.Enums;

namespace SurenosTours.Api.Transport;

internal static class ServiceEndpoints
{
    private static Guid Actor(HttpContext context) => Guid.Parse(context.User.FindFirstValue(ClaimTypes.NameIdentifier)!);
    private static bool Admin(HttpContext context) => context.User.IsInRole(SecurityRoles.Administrator);
    public static void MapServiceEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/api/services").WithTags("services").RequireAuthorization(SecurityPolicies.ManageOperations).AddEndpointFilter<CsrfFilter>();
        Responses<ServicePage>(group.MapGet("", async (int? page, int? pageSize, string? search, ServiceStatus? status, Guid? customerId, TripType? tripType, Currency? currency, string? from, string? to, HttpContext context, [FromServices] TransportServices services, CancellationToken ct) =>
            ApiResults.From(await services.ListAsync(new(page ?? 1, pageSize ?? 20, search, status, customerId, tripType, currency, from, to), Admin(context), ct))))
            .WithSummary("Listar servicios con filtros y paginación en servidor.").WithDescription("from/to requieren ISO 8601 con offset; coincide cualquier trayecto solapado con el intervalo semiabierto.");
        Responses<AvailabilityResponse>(group.MapGet("/availability", async (string? departureAt, string? arrivalAt, int passengerCount, Guid? excludeLegId, [FromServices] TransportServices services, CancellationToken ct) =>
            ApiResults.From(await services.AvailabilityAsync(new(departureAt, arrivalAt, passengerCount, excludeLegId), ct))))
            .WithSummary("Consultar disponibilidad orientativa; siempre se revalida al guardar.");
        Responses<ServiceResponse>(group.MapGet("/{id:guid}", async (Guid id, HttpContext context, [FromServices] TransportServices services, CancellationToken ct) =>
            ApiResults.From(await services.GetAsync(id, Admin(context), ct)))).WithSummary("Consultar servicio, trayectos, recursos, cuenta y versión.");
        Responses<ServiceResponse>(group.MapPost("", async (ServiceRequest request, HttpContext context, [FromServices] TransportServices services, CancellationToken ct) =>
        {
            var result = await services.SaveAsync(null, request, Actor(context), Admin(context), ct);
            return ApiResults.From(result, location: result.Value is null ? null : $"/api/services/{result.Value.Id}");
        }), 201).WithSummary("Registrar un servicio pendiente con itinerario completo.");
        Responses<ServiceResponse>(group.MapPut("/{id:guid}", async (Guid id, ServiceRequest request, HttpContext context, [FromServices] TransportServices services, CancellationToken ct) =>
            ApiResults.From(await services.SaveAsync(id, request, Actor(context), Admin(context), ct)))).WithSummary("Editar un borrador pendiente y sus asignaciones; requiere rowVersion.");
        Responses<ServiceResponse>(group.MapPost("/{id:guid}/confirm", async (Guid id, ConfirmServiceRequest request, HttpContext context, [FromServices] TransportServices services, CancellationToken ct) =>
            ApiResults.From(await services.OperateAsync(id, "confirm", request, null, Actor(context), Admin(context), ct)))).WithSummary("Confirmar servicio y generar una única cuenta por cobrar atómicamente.");
        Responses<ServiceResponse>(group.MapPost("/{id:guid}/cancel", async (Guid id, CancelServiceRequest request, HttpContext context, [FromServices] TransportServices services, CancellationToken ct) =>
            ApiResults.From(await services.OperateAsync(id, "cancel", request, null, Actor(context), Admin(context), ct)))).WithSummary("Cancelar sin actividad financiera; confirmados requieren Administrator.");
        Responses<ServiceResponse>(group.MapPost("/{id:guid}/legs/{legId:guid}/start", async (Guid id, Guid legId, VersionRequest request, HttpContext context, [FromServices] TransportServices services, CancellationToken ct) =>
            ApiResults.From(await services.OperateAsync(id, "start", request, legId, Actor(context), Admin(context), ct)))).WithSummary("Iniciar trayecto confirmado, respetando el orden de ida y vuelta.");
        Responses<ServiceResponse>(group.MapPost("/{id:guid}/legs/{legId:guid}/complete", async (Guid id, Guid legId, VersionRequest request, HttpContext context, [FromServices] TransportServices services, CancellationToken ct) =>
            ApiResults.From(await services.OperateAsync(id, "complete", request, legId, Actor(context), Admin(context), ct)))).WithSummary("Completar trayecto iniciado y completar servicio cuando corresponda.");
    }
    private static RouteHandlerBuilder Responses<T>(RouteHandlerBuilder endpoint, int success = 200) => endpoint.Produces<T>(success)
        .ProducesProblem(400).ProducesProblem(401).ProducesProblem(403).ProducesProblem(404).ProducesProblem(409).ProducesProblem(503);
}

// Reject offset-less timestamps instead of guessing the server's local timezone.
internal sealed class ExplicitOffsetConverter : JsonConverter<DateTimeOffset>
{
    public override DateTimeOffset Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) =>
        reader.TokenType == JsonTokenType.String && TransportServices.TryInstant(reader.GetString(), out var instant) ? instant : throw new JsonException("Timestamp requires an explicit offset.");
    public override void Write(Utf8JsonWriter writer, DateTimeOffset value, JsonSerializerOptions options) => writer.WriteStringValue(value.ToUniversalTime().ToString("O", CultureInfo.InvariantCulture));
}
