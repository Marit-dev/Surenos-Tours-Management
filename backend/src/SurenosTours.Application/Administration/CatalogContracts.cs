using System.ComponentModel.DataAnnotations;
using SurenosTours.Application.Security;
using SurenosTours.Domain.Common;

namespace SurenosTours.Application.Administration;

public sealed record CustomerRequest
{
    [Required, StringLength(100)] public string FirstName { get; init; } = string.Empty;
    [Required, StringLength(100)] public string LastName { get; init; } = string.Empty;
    [Required, StringLength(30)] public string Phone { get; init; } = string.Empty;
    [EmailAddress, StringLength(254)] public string? Email { get; init; }
}

public sealed record DriverRequest
{
    [Required, StringLength(100)] public string FirstName { get; init; } = string.Empty;
    [Required, StringLength(100)] public string LastName { get; init; } = string.Empty;
    [Required, StringLength(30)] public string Phone { get; init; } = string.Empty;
    [Required, StringLength(50)] public string LicenseNumber { get; init; } = string.Empty;
}

public sealed record VehicleRequest
{
    [Required, StringLength(20)] public string LicensePlate { get; init; } = string.Empty;
    [Required, StringLength(200)] public string Description { get; init; } = string.Empty;
    [Range(1, int.MaxValue)] public int Capacity { get; init; }
}

public sealed record CatalogStatusRequest
{
    [Required] public bool? IsActive { get; init; }
}

public sealed record CatalogQuery(int Page = 1, int PageSize = 20, string? Search = null, bool? IsActive = null)
{
    public SecurityFailure? Validate() => Page is < 1 or > 100000 || PageSize is < 1 or > 100
        ? new(SecurityError.Validation, "invalid_pagination", "Paginación no válida.")
        : Search?.Length > 254
            ? new(SecurityError.Validation, "validation_failed", "La búsqueda no puede superar 254 caracteres.") : null;
}

public sealed record CatalogPage<T>(IReadOnlyList<T> Items, int Page, int PageSize, int TotalCount);
public sealed record CustomerResponse(Guid Id, string FirstName, string LastName, string Phone, string? Email, bool IsActive);
public sealed record DriverResponse(Guid Id, string FirstName, string LastName, string Phone, string LicenseNumber, bool IsActive);
public sealed record VehicleResponse(Guid Id, string LicensePlate, string Description, int Capacity, bool IsActive);

// Only catalog persistence; neither IQueryable nor EF types cross this boundary.
public interface ICatalogRepository<T> where T : AuditableEntity
{
    Task<CatalogPage<T>> ListAsync(CatalogQuery query, CancellationToken ct);
    Task<T?> GetAsync(Guid id, CancellationToken ct);
    Task<SecurityFailure?> SaveAsync(T entity, bool creating, string action, Guid actorId, CancellationToken ct);
}
