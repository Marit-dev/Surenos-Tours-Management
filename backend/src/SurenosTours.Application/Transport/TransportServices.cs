using System.Globalization;
using System.Text.RegularExpressions;
using SurenosTours.Application.Security;
using SurenosTours.Domain.Entities;
using SurenosTours.Domain.Enums;

namespace SurenosTours.Application.Transport;

public sealed class TransportServices(IServiceRepository repository)
{
    private static SecurityFailure Error(string code, string message, SecurityError kind = SecurityError.Conflict) => new(kind, code, message);
    private static SecurityResult<Guid> Fail(string code, string message, SecurityError kind = SecurityError.Conflict) => SecurityResult<Guid>.Fail(Error(code, message, kind));
    public static bool TryInstant(string? value, out DateTimeOffset instant) =>
        DateTimeOffset.TryParse(value, CultureInfo.InvariantCulture, DateTimeStyles.None, out instant) &&
        value is not null && Regex.IsMatch(value, @"^\d{4}-\d{2}-\d{2}T\d{2}:\d{2}:\d{2}(?:\.\d{1,7})?(?:Z|[+-]\d{2}:\d{2})$", RegexOptions.IgnoreCase);
    public static bool ValidVersion(string? value)
    {
        if (value is null || value.Length > 16) return false;
        try { return Convert.FromBase64String(value).Length == 8; } catch (FormatException) { return false; }
    }
    public static SecurityFailure? Validate(ServiceRequest r)
    {
        if (r.CustomerId == Guid.Empty || !Enum.IsDefined(r.TripType) || !Enum.IsDefined(r.Currency) || r.PassengerCount <= 0 ||
            r.AgreedAmount <= 0 || r.AgreedAmount > 9999999999999999.99m || decimal.Round(r.AgreedAmount, 2) != r.AgreedAmount ||
            r.Legs is null || r.Legs.Count is < 1 or > 2 || r.Legs.Any(x => x is null || x.DriverId == Guid.Empty || x.VehicleId == Guid.Empty))
            return Error("validation_failed", "Revisa cliente, pasajeros, importe, moneda y trayectos.", SecurityError.Validation);
        try { TransportService.ValidateItinerary(r.TripType, r.Legs.Select(Schedule).ToArray()); }
        catch (ArgumentException) { return Error("invalid_itinerary", "El itinerario debe estar completo, sin duplicados y con horarios y lugares válidos.", SecurityError.Validation); }
        return null;
    }
    private static LegSchedule Schedule(LegRequest leg) => new(leg.LegType, leg.Origin, leg.Destination, leg.DepartureAt, leg.ArrivalAt);

    public Task<SecurityResult<ServicePage>> ListAsync(ServiceQuery q, bool admin, CancellationToken ct)
    {
        DateTimeOffset? from = null, to = null;
        if (q.From is not null) { if (!TryInstant(q.From, out var parsed)) return Task.FromResult(SecurityResult<ServicePage>.Fail(Error("validation_failed", "from requiere fecha ISO 8601 con zona explícita.", SecurityError.Validation))); from = parsed; }
        if (q.To is not null) { if (!TryInstant(q.To, out var parsed)) return Task.FromResult(SecurityResult<ServicePage>.Fail(Error("validation_failed", "to requiere fecha ISO 8601 con zona explícita.", SecurityError.Validation))); to = parsed; }
        if (q.Page is < 1 or > 100000 || q.PageSize is < 1 or > 100 || q.Search?.Length > 254 || q.CustomerId == Guid.Empty ||
            (q.Status.HasValue && !Enum.IsDefined(q.Status.Value)) || (q.TripType.HasValue && !Enum.IsDefined(q.TripType.Value)) ||
            (q.Currency.HasValue && !Enum.IsDefined(q.Currency.Value)) || (from.HasValue && to.HasValue && from >= to))
            return Task.FromResult(SecurityResult<ServicePage>.Fail(Error("validation_failed", "Filtros o paginación no válidos.", SecurityError.Validation)));
        return Read();
        async Task<SecurityResult<ServicePage>> Read() => SecurityResult<ServicePage>.Ok(await repository.ListAsync(q with { Search = q.Search?.Trim() }, from, to, admin, ct));
    }
    public async Task<SecurityResult<ServiceResponse>> GetAsync(Guid id, bool admin, CancellationToken ct) =>
        await repository.GetAsync(id, admin, ct) is { } item ? SecurityResult<ServiceResponse>.Ok(item) : SecurityResult<ServiceResponse>.Fail(Error("service_not_found", "No se encontró el servicio.", SecurityError.NotFound));
    public async Task<SecurityResult<AvailabilityResponse>> AvailabilityAsync(AvailabilityQuery q, CancellationToken ct)
    {
        if (!TryInstant(q.DepartureAt, out var departure) || !TryInstant(q.ArrivalAt, out var arrival) || departure >= arrival || q.PassengerCount <= 0 || q.ExcludeLegId == Guid.Empty)
            return SecurityResult<AvailabilityResponse>.Fail(Error("validation_failed", "Indica intervalo con zona explícita y pasajeros positivos.", SecurityError.Validation));
        return SecurityResult<AvailabilityResponse>.Ok(await repository.AvailabilityAsync(departure, arrival, q.PassengerCount, q.ExcludeLegId, ct));
    }

    private static async Task<SecurityFailure?> ValidateResources(IServiceWork work, TransportService service, bool complete, CancellationToken ct)
    {
        if (await work.CustomerAsync(service.CustomerId, ct) is not { IsActive: true }) return Error("inactive_customer", "El cliente debe existir y estar activo.");
        foreach (var leg in service.Itinerary().Where(x => x.Status is not (ServiceLegStatus.Completed or ServiceLegStatus.Cancelled)))
        {
            if (complete && (leg.DriverId is null || leg.VehicleId is null)) return Error("incomplete_assignment", "Todos los trayectos requieren conductor y vehículo.");
            if (leg.DriverId.HasValue && await work.DriverAsync(leg.DriverId.Value, ct) is not { IsActive: true }) return Error("inactive_driver", "El conductor debe existir y estar activo.");
            if (leg.VehicleId.HasValue)
            {
                var vehicle = await work.VehicleAsync(leg.VehicleId.Value, ct);
                if (vehicle is not { IsActive: true }) return Error("inactive_vehicle", "El vehículo debe existir y estar activo.");
                if (vehicle.Capacity < service.PassengerCount) return Error("insufficient_capacity", "El vehículo no tiene capacidad suficiente.");
            }
            if (await work.OverlapsAsync(service.Id, leg.DriverId, leg.VehicleId, leg.DepartureAt, leg.ArrivalAt, ct)) return Error("resource_unavailable", "El conductor o vehículo tiene una reserva incompatible.");
        }
        return null;
    }

    public Task<SecurityResult<ServiceResponse>> SaveAsync(Guid? id, ServiceRequest request, Guid actor, bool admin, CancellationToken ct)
    {
        if (Validate(request) is { } error) return Task.FromResult(SecurityResult<ServiceResponse>.Fail(error));
        if (id.HasValue && !ValidVersion(request.RowVersion)) return Task.FromResult(SecurityResult<ServiceResponse>.Fail(Error("invalid_version", "Se requiere rowVersion válido.", SecurityError.Validation)));
        return repository.MutateAsync(async work =>
        {
            TransportService service;
            if (id.HasValue)
            {
                var found = await work.LoadAsync(id.Value, ct);
                if (found is null) return Fail("service_not_found", "No se encontró el servicio.", SecurityError.NotFound);
                service = found;
                if (Convert.ToBase64String(service.RowVersion) != request.RowVersion) return Fail("service_concurrency_conflict", "El servicio cambió. Consulta de nuevo antes de editar.");
                if (service.Status != ServiceStatus.Pending) return Fail("invalid_service_state", "Solo se editan servicios pendientes; reasignación posterior bloqueada.");
            }
            else
            {
                var outbound = request.Legs!.Single(x => x.LegType == LegType.Outbound);
                service = new TransportService("SRV-" + Guid.NewGuid().ToString("N")[..26], request.CustomerId, request.TripType, request.PassengerCount, request.AgreedAmount, request.Currency, outbound.Origin, outbound.Destination, outbound.DepartureAt, outbound.ArrivalAt, actor);
                work.Add(service);
            }
            service.Revise(request.CustomerId, request.TripType, request.PassengerCount, request.AgreedAmount, request.Currency, request.Legs!.Select(Schedule).ToArray(), actor);
            foreach (var leg in service.Itinerary())
            {
                var input = request.Legs!.Single(x => x.LegType == leg.LegType);
                var driver = input.DriverId.HasValue ? await work.DriverAsync(input.DriverId.Value, ct) : null;
                var vehicle = input.VehicleId.HasValue ? await work.VehicleAsync(input.VehicleId.Value, ct) : null;
                if (input.DriverId.HasValue && driver is not { IsActive: true }) return Fail("inactive_driver", "El conductor debe existir y estar activo.");
                if (input.VehicleId.HasValue && vehicle is not { IsActive: true }) return Fail("inactive_vehicle", "El vehículo debe existir y estar activo.");
                if (leg.DriverId != input.DriverId || leg.VehicleId != input.VehicleId) work.Audit("ServiceLegAssigned", "ServiceLeg", leg.Id, actor);
                leg.SetPendingAssignment(driver, vehicle, actor);
            }
            if (await ValidateResources(work, service, false, ct) is { } failure) return SecurityResult<Guid>.Fail(failure);
            work.Audit(id.HasValue ? "TransportServiceUpdated" : "TransportServiceCreated", "TransportService", service.Id, actor);
            return SecurityResult<Guid>.Ok(service.Id);
        }, admin, ct);
    }

    public Task<SecurityResult<ServiceResponse>> OperateAsync(Guid id, string operation, VersionRequest request, Guid? legId, Guid actor, bool admin, CancellationToken ct)
    {
        if (!ValidVersion(request.RowVersion) || request is CancelServiceRequest cancel && (string.IsNullOrWhiteSpace(cancel.Reason) || cancel.Reason.Trim().Length > 500))
            return Task.FromResult(SecurityResult<ServiceResponse>.Fail(Error("validation_failed", "Se requiere rowVersion válido y motivo de cancelación de hasta 500 caracteres.", SecurityError.Validation)));
        return repository.MutateAsync(async work =>
        {
            var service = await work.LoadAsync(id, ct);
            if (service is null) return Fail("service_not_found", "No se encontró el servicio.", SecurityError.NotFound);
            var leg = legId.HasValue ? service.Itinerary().SingleOrDefault(x => x.Id == legId) : null;
            if (legId.HasValue && leg is null) return Fail("leg_not_found", "El trayecto no pertenece al servicio.", SecurityError.NotFound);
            var account = await work.ReceivableAsync(id, ct);
            if (operation == "cancel" && service.Status == ServiceStatus.Confirmed && !admin) return Fail("forbidden", "La cancelación confirmada requiere Administrator.", SecurityError.Forbidden);
            if (operation == "confirm" && service.Status == ServiceStatus.Confirmed && account is { IsVoided: false } && account.Amount == service.AgreedAmount && account.Currency == service.Currency ||
                operation == "cancel" && service.Status == ServiceStatus.Cancelled || operation == "start" && leg?.Status == ServiceLegStatus.InProgress || operation == "complete" && leg?.Status == ServiceLegStatus.Completed)
                return SecurityResult<Guid>.Ok(id);
            if (Convert.ToBase64String(service.RowVersion) != request.RowVersion) return Fail("service_concurrency_conflict", "El servicio cambió. Consulta de nuevo antes de continuar.");
            try
            {
                switch (operation)
                {
                    case "confirm":
                        if (service.Status != ServiceStatus.Pending || account is not null) return Fail("invalid_service_state", "No se puede confirmar este servicio.");
                        if (await ValidateResources(work, service, true, ct) is { } invalid) return SecurityResult<Guid>.Fail(invalid);
                        service.Confirm(actor);
                        account = new AccountReceivable(service, (request as ConfirmServiceRequest)?.DueDate, actor); work.Add(account);
                        work.Audit("AccountReceivableCreated", "AccountReceivable", account.Id, actor);
                        break;
                    case "cancel":
                        if (service.Status is not (ServiceStatus.Pending or ServiceStatus.Confirmed)) return Fail("invalid_service_state", "Solo se cancelan servicios pendientes o confirmados sin iniciar.");
                        if (await work.HasFinancialActivityAsync(id, account?.Id, ct)) return Fail("financial_activity", "Hay movimientos u obligaciones vigentes que requieren tratamiento financiero.");
                        if (service.Status == ServiceStatus.Confirmed && (account is null || account.IsVoided || account.Amount != service.AgreedAmount || account.Currency != service.Currency)) return Fail("financial_integrity", "La cuenta no es consistente con el servicio.");
                        if (account is { IsVoided: false }) { account.Void(((CancelServiceRequest)request).Reason, actor); work.Audit("AccountReceivableVoided", "AccountReceivable", account.Id, actor); }
                        service.Cancel(actor); break;
                    case "start":
                        if (await ValidateResources(work, service, true, ct) is { } unavailable) return SecurityResult<Guid>.Fail(unavailable);
                        service.StartLeg(legId!.Value, actor); work.Audit("ServiceLegStarted", "ServiceLeg", legId.Value, actor); break;
                    case "complete":
                        service.CompleteLeg(legId!.Value, actor); work.Audit("ServiceLegCompleted", "ServiceLeg", legId.Value, actor);
                        if (service.Status == ServiceStatus.Completed) work.Audit("TransportServiceCompleted", "TransportService", id, actor); break;
                    default: return Fail("invalid_operation", "Operación no permitida.", SecurityError.Validation);
                }
            }
            catch (InvalidOperationException) { return Fail("invalid_service_state", "La transición operativa no está permitida."); }
            catch (ArgumentException) { return Fail("invalid_itinerary", "El itinerario no es válido."); }
            var eventType = operation switch { "confirm" => "TransportServiceConfirmed", "cancel" => "TransportServiceCancelled", _ => "TransportServiceProgressed" };
            work.Audit(eventType, "TransportService", id, actor, (request as CancelServiceRequest)?.Reason);
            return SecurityResult<Guid>.Ok(id);
        }, admin, ct);
    }
}
