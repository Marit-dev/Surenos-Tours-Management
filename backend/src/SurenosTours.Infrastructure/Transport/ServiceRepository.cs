using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using SurenosTours.Application.Security;
using SurenosTours.Application.Transport;
using SurenosTours.Domain.Entities;
using SurenosTours.Domain.Enums;
using SurenosTours.Infrastructure.Persistence;

namespace SurenosTours.Infrastructure.Transport;

internal sealed class ServiceRepository(ApplicationDbContext database) : IServiceRepository, IServiceWork
{
    private TransportService? changingService;
    private readonly HashSet<Guid> originalLegIds = [];
    private IQueryable<ServiceLeg> Reserved => from leg in database.ServiceLegs
        join service in database.TransportServices on leg.TransportServiceId equals service.Id
        where service.Status != ServiceStatus.Cancelled && (leg.Status == ServiceLegStatus.Pending || leg.Status == ServiceLegStatus.Confirmed || leg.Status == ServiceLegStatus.InProgress) select leg;

    public async Task<SecurityResult<ServiceResponse>> MutateAsync(Func<IServiceWork, Task<SecurityResult<Guid>>> action, bool administrator, CancellationToken ct)
    {
        await using var transaction = await OperationalTransactions.BeginAsync(database, ct);
        changingService = null; originalLegIds.Clear();
        try
        {
            var result = await action(this);
            if (result.Failure is { } failure) return SecurityResult<ServiceResponse>.Fail(failure);
            if (changingService is not null)
                foreach (var leg in changingService.Legs.Where(x => !originalLegIds.Contains(x.Id))) database.Entry(leg).State = EntityState.Added;
            await database.SaveChangesAsync(ct);
            var response = await GetAsync(result.Value, administrator, ct);
            await transaction.CommitAsync(ct);
            return SecurityResult<ServiceResponse>.Ok(response!);
        }
        catch (DbUpdateConcurrencyException) { return Conflict("service_concurrency_conflict", "El servicio cambió durante la operación."); }
        catch (DbUpdateException error) when (error.InnerException is SqlException { Number: 2601 or 2627 }) { return Conflict("service_uniqueness_conflict", "Conflicto de unicidad. Consulta el servicio antes de reintentar."); }
    }
    private static SecurityResult<ServiceResponse> Conflict(string code, string text) => SecurityResult<ServiceResponse>.Fail(new(SecurityError.Conflict, code, text));
    public async Task<TransportService?> LoadAsync(Guid id, CancellationToken ct)
    {
        var service = await database.TransportServices.Include(x => x.Legs).SingleOrDefaultAsync(x => x.Id == id, ct);
        changingService = service;
        if (service is not null) originalLegIds.UnionWith(service.Legs.Select(x => x.Id));
        return service;
    }
    public Task<Customer?> CustomerAsync(Guid id, CancellationToken ct) => database.Customers.SingleOrDefaultAsync(x => x.Id == id, ct);
    public Task<Driver?> DriverAsync(Guid id, CancellationToken ct) => database.Drivers.SingleOrDefaultAsync(x => x.Id == id, ct);
    public Task<Vehicle?> VehicleAsync(Guid id, CancellationToken ct) => database.Vehicles.SingleOrDefaultAsync(x => x.Id == id, ct);
    public Task<bool> OverlapsAsync(Guid serviceId, Guid? driver, Guid? vehicle, DateTimeOffset departure, DateTimeOffset arrival, CancellationToken ct) =>
        Reserved.AnyAsync(x => x.TransportServiceId != serviceId && x.DepartureAt < arrival && x.ArrivalAt > departure &&
            ((driver != null && x.DriverId == driver) || (vehicle != null && x.VehicleId == vehicle)), ct);
    public Task<AccountReceivable?> ReceivableAsync(Guid serviceId, CancellationToken ct) => database.AccountsReceivable.SingleOrDefaultAsync(x => x.TransportServiceId == serviceId, ct);
    public async Task<bool> HasFinancialActivityAsync(Guid serviceId, Guid? receivableId, CancellationToken ct) =>
        await database.IncomeTransactions.AnyAsync(x => !x.IsVoided && (x.TransportServiceId == serviceId || (receivableId != null && x.AccountReceivableId == receivableId)), ct) ||
        await database.AccountsPayable.AnyAsync(x => x.TransportServiceId == serviceId && !x.IsVoided, ct) ||
        await (from expense in database.ExpenseTransactions
               join account in database.AccountsPayable on expense.AccountPayableId equals account.Id into accounts
               from account in accounts.DefaultIfEmpty()
               where !expense.IsVoided && (expense.TransportServiceId == serviceId || account != null && account.TransportServiceId == serviceId) select expense.Id).AnyAsync(ct);
    public void Add(TransportService service) { changingService = service; database.TransportServices.Add(service); }
    public void Add(AccountReceivable account) => database.AccountsReceivable.Add(account);
    public void Audit(string action, string entityType, Guid entityId, Guid actor, string? reason = null) =>
        database.AuditLogs.Add(new AuditLog(action, entityType, entityId, reason is null ? "Operación de servicio de transporte." : "Cancelación: " + reason.Trim(), actor));

    public async Task<ServiceResponse?> GetAsync(Guid id, bool administrator, CancellationToken ct)
    {
        var service = await database.TransportServices.AsNoTracking().Include(x => x.Legs).SingleOrDefaultAsync(x => x.Id == id, ct);
        return service is null ? null : await DescribeAsync(service, administrator, ct);
    }
    private async Task<ServiceResponse> DescribeAsync(TransportService service, bool administrator, CancellationToken ct)
    {
        var customer = await database.Customers.AsNoTracking().SingleAsync(x => x.Id == service.CustomerId, ct);
        var driverIds = service.Legs.Where(x => x.DriverId.HasValue).Select(x => x.DriverId!.Value).ToArray();
        var vehicleIds = service.Legs.Where(x => x.VehicleId.HasValue).Select(x => x.VehicleId!.Value).ToArray();
        var drivers = await database.Drivers.AsNoTracking().Where(x => driverIds.Contains(x.Id)).ToDictionaryAsync(x => x.Id, ct);
        var vehicles = await database.Vehicles.AsNoTracking().Where(x => vehicleIds.Contains(x.Id)).ToDictionaryAsync(x => x.Id, ct);
        var account = await database.AccountsReceivable.AsNoTracking().Where(x => x.TransportServiceId == service.Id).Select(x => (Guid?)x.Id).SingleOrDefaultAsync(ct);
        string[] actions = service.Status switch
        {
            ServiceStatus.Pending => ["edit", "confirm", "cancel"],
            ServiceStatus.Confirmed => administrator ? ["start", "cancel"] : ["start"],
            ServiceStatus.InProgress => ["start", "complete"], _ => []
        };
        LegResponse DescribeLeg(ServiceLeg x) => new(x.Id, x.LegType, x.Origin, x.Destination, x.DepartureAt, x.ArrivalAt, x.DriverId,
                x.DriverId.HasValue && drivers.TryGetValue(x.DriverId.Value, out var driver) ? driver.FirstName + " " + driver.LastName : null,
                x.VehicleId, x.VehicleId.HasValue && vehicles.TryGetValue(x.VehicleId.Value, out var vehicle) ? vehicle.LicensePlate : null, x.Status);
        return new(service.Id, service.Code, customer.Id, customer.FirstName + " " + customer.LastName, service.TripType, service.PassengerCount, service.AgreedAmount, service.Currency, service.Status,
            service.Itinerary().OrderBy(x => x.LegType).Select(DescribeLeg).ToArray(), account, Convert.ToBase64String(service.RowVersion), actions,
            service.Legs.Where(x => !service.Itinerary().Contains(x)).Select(DescribeLeg).ToArray());
    }
    public async Task<ServicePage> ListAsync(ServiceQuery query, DateTimeOffset? from, DateTimeOffset? to, bool administrator, CancellationToken ct)
    {
        var found = database.TransportServices.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var search = query.Search;
            found = from service in found join customer in database.Customers on service.CustomerId equals customer.Id
                    where service.Code.Contains(search) || customer.FirstName.Contains(search) || customer.LastName.Contains(search) ||
                    database.ServiceLegs.Any(x => x.TransportServiceId == service.Id && (x.Origin.Contains(search) || x.Destination.Contains(search))) select service;
        }
        if (query.Status.HasValue) found = found.Where(x => x.Status == query.Status.Value);
        if (query.CustomerId.HasValue) found = found.Where(x => x.CustomerId == query.CustomerId.Value);
        if (query.TripType.HasValue) found = found.Where(x => x.TripType == query.TripType.Value);
        if (query.Currency.HasValue) found = found.Where(x => x.Currency == query.Currency.Value);
        if (from.HasValue || to.HasValue) found = found.Where(s => database.ServiceLegs.Any(l => l.TransportServiceId == s.Id && (!from.HasValue || l.ArrivalAt > from.Value) && (!to.HasValue || l.DepartureAt < to.Value)));
        var total = await found.CountAsync(ct);
        var page = await found.OrderByDescending(x => x.CreatedAt).ThenBy(x => x.Id).Skip((query.Page - 1) * query.PageSize).Take(query.PageSize).Include(x => x.Legs).ToListAsync(ct);
        var items = new List<ServiceResponse>();
        foreach (var item in page) items.Add(await DescribeAsync(item, administrator, ct));
        return new(items, query.Page, query.PageSize, total);
    }
    public async Task<AvailabilityResponse> AvailabilityAsync(DateTimeOffset departure, DateTimeOffset arrival, int passengers, Guid? excludeLeg, CancellationToken ct)
    {
        var busy = Reserved.Where(x => x.Id != excludeLeg && x.DepartureAt < arrival && x.ArrivalAt > departure);
        var drivers = await database.Drivers.AsNoTracking().Where(x => x.IsActive && !busy.Any(l => l.DriverId == x.Id)).OrderBy(x => x.LastName).ThenBy(x => x.Id).Select(x => new ResourceResponse(x.Id, x.FirstName + " " + x.LastName)).ToListAsync(ct);
        var vehicles = await database.Vehicles.AsNoTracking().Where(x => x.IsActive && x.Capacity >= passengers && !busy.Any(l => l.VehicleId == x.Id)).OrderBy(x => x.LicensePlate).ThenBy(x => x.Id).Select(x => new VehicleAvailabilityResponse(x.Id, x.LicensePlate, x.Description, x.Capacity)).ToListAsync(ct);
        return new(drivers, vehicles);
    }
}
