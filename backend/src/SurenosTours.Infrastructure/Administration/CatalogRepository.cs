using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using SurenosTours.Application.Administration;
using SurenosTours.Application.Security;
using SurenosTours.Domain.Common;
using SurenosTours.Domain.Entities;
using SurenosTours.Domain.Enums;
using SurenosTours.Infrastructure.Persistence;

namespace SurenosTours.Infrastructure.Administration;

internal sealed class CatalogRepository<T>(ApplicationDbContext database) : ICatalogRepository<T> where T : AuditableEntity
{
    public async Task<T?> GetAsync(Guid id, CancellationToken ct) =>
        await database.Set<T>().AsNoTracking().SingleOrDefaultAsync(x => x.Id == id, ct);

    public async Task<CatalogPage<T>> ListAsync(CatalogQuery query, CancellationToken ct)
    {
        var search = query.Search;
        var found = database.Set<T>().AsNoTracking();
        if (!string.IsNullOrEmpty(search))
        {
            if (typeof(T) == typeof(Customer)) found = (IQueryable<T>)database.Customers.AsNoTracking().Where(x => x.FirstName.Contains(search) || x.LastName.Contains(search) || x.Phone.Contains(search) || (x.Email != null && x.Email.Contains(search)));
            else if (typeof(T) == typeof(Driver)) found = (IQueryable<T>)database.Drivers.AsNoTracking().Where(x => x.FirstName.Contains(search) || x.LastName.Contains(search) || x.Phone.Contains(search) || x.LicenseNumber.Contains(search));
            else found = (IQueryable<T>)database.Vehicles.AsNoTracking().Where(x => x.LicensePlate.Contains(search) || x.Description.Contains(search));
        }
        if (query.IsActive.HasValue) found = found.Where(x => EF.Property<bool>(x, "IsActive") == query.IsActive.Value);
        var total = await found.CountAsync(ct);
        var ordered = typeof(T) == typeof(Vehicle)
            ? found.OrderBy(x => EF.Property<string>(x, "LicensePlate")).ThenBy(x => x.Id)
            : found.OrderBy(x => EF.Property<string>(x, "LastName")).ThenBy(x => EF.Property<string>(x, "FirstName")).ThenBy(x => x.Id);
        var items = await ordered.Skip((query.Page - 1) * query.PageSize).Take(query.PageSize).ToListAsync(ct);
        return new(items, query.Page, query.PageSize, total);
    }

    private Task<bool> HasOpenOperationsAsync(Guid id, CancellationToken ct)
    {
        if (typeof(T) == typeof(Customer)) return database.TransportServices.AnyAsync(x => x.CustomerId == id &&
            (x.Status == ServiceStatus.Pending || x.Status == ServiceStatus.Confirmed || x.Status == ServiceStatus.InProgress), ct);
        var legs = database.ServiceLegs.Where(x => x.Status == ServiceLegStatus.Pending || x.Status == ServiceLegStatus.Confirmed || x.Status == ServiceLegStatus.InProgress);
        legs = typeof(T) == typeof(Driver) ? legs.Where(x => x.DriverId == id) : legs.Where(x => x.VehicleId == id);
        return (from leg in legs join service in database.TransportServices on leg.TransportServiceId equals service.Id
                where service.Status != ServiceStatus.Cancelled select leg.Id).AnyAsync(ct);
    }

    public async Task<SecurityFailure?> SaveAsync(T entity, bool creating, string action, Guid actorId, CancellationToken ct)
    {
        await using var transaction = await OperationalTransactions.BeginAsync(database, ct);
        // The session middleware may have tracked Identity data; catalog DTOs never bind to those entities.
        database.ChangeTracker.Clear();
        if (action == "Deactivated" && await HasOpenOperationsAsync(entity.Id, ct))
            return new(SecurityError.Conflict, "catalog_in_use", "El registro tiene operaciones abiertas y no puede desactivarse.");
        if (entity is Vehicle vehicle && action == "Updated" && await
            (from leg in database.ServiceLegs join service in database.TransportServices on leg.TransportServiceId equals service.Id
             where leg.VehicleId == vehicle.Id && (leg.Status == ServiceLegStatus.Pending || leg.Status == ServiceLegStatus.Confirmed || leg.Status == ServiceLegStatus.InProgress)
                && service.Status != ServiceStatus.Cancelled && service.PassengerCount > vehicle.Capacity select leg.Id).AnyAsync(ct))
            return new(SecurityError.Conflict, "vehicle_capacity_in_use", "La capacidad no puede ser menor a los pasajeros de asignaciones abiertas.");
        if (creating) database.Add(entity);
        else
        {
            database.Attach(entity);
            // Do not overwrite creation metadata when updating a detached entity.
            if (action == "Updated")
            {
                var fields = typeof(T) == typeof(Customer) ? new[] { "FirstName", "LastName", "Phone", "Email" }
                    : typeof(T) == typeof(Driver) ? ["FirstName", "LastName", "Phone", "LicenseNumber"]
                    : new[] { "LicensePlate", "Description", "Capacity" };
                foreach (var field in fields) database.Entry(entity).Property(field).IsModified = true;
            }
            else database.Entry(entity).Property("IsActive").IsModified = true;
            database.Entry(entity).Property(x => x.UpdatedAt).IsModified = true;
            database.Entry(entity).Property(x => x.UpdatedByUserId).IsModified = true;
        }
        database.AuditLogs.Add(new AuditLog(typeof(T).Name + action, typeof(T).Name, entity.Id,
            "Operación de catálogo administrativo.", actorId));
        try
        {
            await database.SaveChangesAsync(ct);
            await database.Entry(entity).ReloadAsync(ct);
            await transaction.CommitAsync(ct);
            return null;
        }
        catch (DbUpdateException error) when (typeof(T) == typeof(Vehicle) && error.InnerException is SqlException { Number: 2601 or 2627 })
        {
            return new(SecurityError.Conflict, "duplicate_license_plate", "La placa ya está registrada.");
        }
        catch (DbUpdateConcurrencyException)
        {
            return new(SecurityError.Conflict, "catalog_concurrency_conflict", "El registro cambió durante la operación.");
        }
    }
}
