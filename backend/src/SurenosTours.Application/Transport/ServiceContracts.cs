using SurenosTours.Application.Security;
using SurenosTours.Domain.Entities;
using SurenosTours.Domain.Enums;

namespace SurenosTours.Application.Transport;

public sealed record LegRequest(LegType LegType, string Origin, string Destination, DateTimeOffset DepartureAt, DateTimeOffset ArrivalAt, Guid? DriverId = null, Guid? VehicleId = null);
public sealed record ServiceRequest(Guid CustomerId, TripType TripType, int PassengerCount, decimal AgreedAmount, Currency Currency, IReadOnlyList<LegRequest>? Legs, string? RowVersion = null);
public record VersionRequest(string? RowVersion);
public sealed record ConfirmServiceRequest(string? RowVersion, DateOnly? DueDate = null) : VersionRequest(RowVersion);
public sealed record CancelServiceRequest(string? RowVersion, string Reason) : VersionRequest(RowVersion);
public sealed record ServiceQuery(int Page = 1, int PageSize = 20, string? Search = null, ServiceStatus? Status = null, Guid? CustomerId = null, TripType? TripType = null, Currency? Currency = null, string? From = null, string? To = null);
public sealed record AvailabilityQuery(string? DepartureAt, string? ArrivalAt, int PassengerCount, Guid? ExcludeLegId = null);
public sealed record ResourceResponse(Guid Id, string Label);
public sealed record VehicleAvailabilityResponse(Guid Id, string LicensePlate, string Description, int Capacity);
public sealed record AvailabilityResponse(IReadOnlyList<ResourceResponse> Drivers, IReadOnlyList<VehicleAvailabilityResponse> Vehicles);
public sealed record LegResponse(Guid Id, LegType LegType, string Origin, string Destination, DateTimeOffset DepartureAt, DateTimeOffset ArrivalAt, Guid? DriverId, string? DriverName, Guid? VehicleId, string? LicensePlate, ServiceLegStatus Status);
public sealed record ServiceResponse(Guid Id, string Code, Guid CustomerId, string CustomerName, TripType TripType, int PassengerCount, decimal AgreedAmount, Currency Currency, ServiceStatus Status, IReadOnlyList<LegResponse> Legs, Guid? AccountReceivableId, string RowVersion, IReadOnlyList<string> AvailableActions, IReadOnlyList<LegResponse> HistoricalLegs);
public sealed record ServicePage(IReadOnlyList<ServiceResponse> Items, int Page, int PageSize, int TotalCount);

// The transaction callback keeps use cases in Application. Infrastructure owns SQL and commit/rollback.
public interface IServiceWork
{
    Task<TransportService?> LoadAsync(Guid id, CancellationToken ct);
    Task<Customer?> CustomerAsync(Guid id, CancellationToken ct);
    Task<Driver?> DriverAsync(Guid id, CancellationToken ct);
    Task<Vehicle?> VehicleAsync(Guid id, CancellationToken ct);
    Task<bool> OverlapsAsync(Guid serviceId, Guid? driver, Guid? vehicle, DateTimeOffset departure, DateTimeOffset arrival, CancellationToken ct);
    Task<AccountReceivable?> ReceivableAsync(Guid serviceId, CancellationToken ct);
    Task<bool> HasFinancialActivityAsync(Guid serviceId, Guid? receivableId, CancellationToken ct);
    void Add(TransportService service);
    void Add(AccountReceivable account);
    void Audit(string action, string entityType, Guid entityId, Guid actor, string? reason = null);
}
public interface IServiceRepository
{
    Task<ServicePage> ListAsync(ServiceQuery query, DateTimeOffset? from, DateTimeOffset? to, bool administrator, CancellationToken ct);
    Task<ServiceResponse?> GetAsync(Guid id, bool administrator, CancellationToken ct);
    Task<AvailabilityResponse> AvailabilityAsync(DateTimeOffset departure, DateTimeOffset arrival, int passengers, Guid? excludeLeg, CancellationToken ct);
    Task<SecurityResult<ServiceResponse>> MutateAsync(Func<IServiceWork, Task<SecurityResult<Guid>>> action, bool administrator, CancellationToken ct);
}
