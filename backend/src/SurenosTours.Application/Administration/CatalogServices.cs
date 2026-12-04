using SurenosTours.Application.Security;
using SurenosTours.Domain.Common;
using SurenosTours.Domain.Entities;

namespace SurenosTours.Application.Administration;

// A shared workflow for the three identical catalog use cases, with resource-specific DTOs and domain methods.
public abstract class CatalogService<TEntity, TRequest, TResponse>(ICatalogRepository<TEntity> repository)
    where TEntity : AuditableEntity where TRequest : class
{
    protected abstract TRequest Normalize(TRequest request);
    protected abstract TEntity Create(TRequest request, Guid actor);
    protected abstract void Update(TEntity entity, TRequest request, Guid actor);
    protected abstract void SetActive(TEntity entity, bool active, Guid actor);
    protected abstract TResponse Describe(TEntity entity);
    private static SecurityFailure Missing => new(SecurityError.NotFound, "catalog_not_found", "No se encontró el registro solicitado.");

    public async Task<SecurityResult<CatalogPage<TResponse>>> ListAsync(CatalogQuery query, CancellationToken ct)
    {
        if (query.Validate() is { } error) return SecurityResult<CatalogPage<TResponse>>.Fail(error);
        var page = await repository.ListAsync(query with { Search = query.Search?.Trim() }, ct);
        return SecurityResult<CatalogPage<TResponse>>.Ok(new(page.Items.Select(Describe).ToArray(), page.Page, page.PageSize, page.TotalCount));
    }

    public async Task<SecurityResult<TResponse>> GetAsync(Guid id, CancellationToken ct)
    {
        var entity = await repository.GetAsync(id, ct);
        return entity is null ? SecurityResult<TResponse>.Fail(Missing) : SecurityResult<TResponse>.Ok(Describe(entity));
    }

    public async Task<SecurityResult<TResponse>> CreateAsync(TRequest request, Guid actor, CancellationToken ct)
    {
        request = Normalize(request);
        if (SecurityValidation.Validate(request) is { } error) return SecurityResult<TResponse>.Fail(error);
        var entity = Create(request, actor);
        var failure = await repository.SaveAsync(entity, true, "Created", actor, ct);
        return failure is null ? SecurityResult<TResponse>.Ok(Describe(entity)) : SecurityResult<TResponse>.Fail(failure);
    }

    public async Task<SecurityResult<TResponse>> UpdateAsync(Guid id, TRequest request, Guid actor, CancellationToken ct)
    {
        request = Normalize(request);
        if (SecurityValidation.Validate(request) is { } error) return SecurityResult<TResponse>.Fail(error);
        var entity = await repository.GetAsync(id, ct);
        if (entity is null) return SecurityResult<TResponse>.Fail(Missing);
        Update(entity, request, actor);
        var failure = await repository.SaveAsync(entity, false, "Updated", actor, ct);
        return failure is null ? SecurityResult<TResponse>.Ok(Describe(entity)) : SecurityResult<TResponse>.Fail(failure);
    }

    public async Task<SecurityResult<TResponse>> SetStatusAsync(Guid id, CatalogStatusRequest request, Guid actor, CancellationToken ct)
    {
        if (SecurityValidation.Validate(request) is { } error) return SecurityResult<TResponse>.Fail(error);
        var entity = await repository.GetAsync(id, ct);
        if (entity is null) return SecurityResult<TResponse>.Fail(Missing);
        SetActive(entity, request.IsActive!.Value, actor);
        var failure = await repository.SaveAsync(entity, false, request.IsActive.Value ? "Activated" : "Deactivated", actor, ct);
        return failure is null ? SecurityResult<TResponse>.Ok(Describe(entity)) : SecurityResult<TResponse>.Fail(failure);
    }
}

public sealed class CustomerCatalog(ICatalogRepository<Customer> repository) : CatalogService<Customer, CustomerRequest, CustomerResponse>(repository)
{
    protected override CustomerRequest Normalize(CustomerRequest r) => r with { FirstName = r.FirstName?.Trim() ?? "", LastName = r.LastName?.Trim() ?? "", Phone = r.Phone?.Trim() ?? "", Email = string.IsNullOrWhiteSpace(r.Email) ? null : r.Email.Trim() };
    protected override Customer Create(CustomerRequest r, Guid actor) => new(r.FirstName, r.LastName, r.Phone, r.Email, actor);
    protected override void Update(Customer e, CustomerRequest r, Guid actor) => e.Update(r.FirstName, r.LastName, r.Phone, r.Email, actor);
    protected override void SetActive(Customer e, bool active, Guid actor) { if (active) e.Activate(actor); else e.Deactivate(actor); }
    protected override CustomerResponse Describe(Customer e) => new(e.Id, e.FirstName, e.LastName, e.Phone, e.Email, e.IsActive);
}

public sealed class DriverCatalog(ICatalogRepository<Driver> repository) : CatalogService<Driver, DriverRequest, DriverResponse>(repository)
{
    protected override DriverRequest Normalize(DriverRequest r) => r with { FirstName = r.FirstName?.Trim() ?? "", LastName = r.LastName?.Trim() ?? "", Phone = r.Phone?.Trim() ?? "", LicenseNumber = r.LicenseNumber?.Trim() ?? "" };
    protected override Driver Create(DriverRequest r, Guid actor) => new(r.FirstName, r.LastName, r.Phone, r.LicenseNumber, actor);
    protected override void Update(Driver e, DriverRequest r, Guid actor) => e.Update(r.FirstName, r.LastName, r.Phone, r.LicenseNumber, actor);
    protected override void SetActive(Driver e, bool active, Guid actor) { if (active) e.Activate(actor); else e.Deactivate(actor); }
    protected override DriverResponse Describe(Driver e) => new(e.Id, e.FirstName, e.LastName, e.Phone, e.LicenseNumber, e.IsActive);
}

public sealed class VehicleCatalog(ICatalogRepository<Vehicle> repository) : CatalogService<Vehicle, VehicleRequest, VehicleResponse>(repository)
{
    protected override VehicleRequest Normalize(VehicleRequest r) => r with { LicensePlate = r.LicensePlate?.Trim().ToUpperInvariant() ?? "", Description = r.Description?.Trim() ?? "" };
    protected override Vehicle Create(VehicleRequest r, Guid actor) => new(r.LicensePlate, r.Description, r.Capacity, actor);
    protected override void Update(Vehicle e, VehicleRequest r, Guid actor) => e.Update(r.LicensePlate, r.Description, r.Capacity, actor);
    protected override void SetActive(Vehicle e, bool active, Guid actor) { if (active) e.Activate(actor); else e.Deactivate(actor); }
    protected override VehicleResponse Describe(Vehicle e) => new(e.Id, e.LicensePlate, e.Description, e.Capacity, e.IsActive);
}
