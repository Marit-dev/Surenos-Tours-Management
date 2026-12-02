using System.ComponentModel.DataAnnotations;

namespace SurenosTours.Application.Security;

public sealed class LoginRequest
{
    [Required, EmailAddress, StringLength(254)]
    public string Email { get; init; } = string.Empty;
    [Required, StringLength(128)]
    public string Password { get; init; } = string.Empty;
}

public sealed class ChangePasswordRequest
{
    [Required, StringLength(128)]
    public string CurrentPassword { get; init; } = string.Empty;
    [Required, StringLength(128, MinimumLength = 12)]
    public string NewPassword { get; init; } = string.Empty;
}

public sealed class CreateUserRequest
{
    [Required, EmailAddress, StringLength(254)]
    public string Email { get; init; } = string.Empty;
    [Required, StringLength(200)]
    public string DisplayName { get; init; } = string.Empty;
    [Required, StringLength(128, MinimumLength = 12)]
    public string Password { get; init; } = string.Empty;
    [Required]
    public string Role { get; init; } = string.Empty;
}

public sealed class UpdateUserRequest
{
    [Required, EmailAddress, StringLength(254)]
    public string Email { get; init; } = string.Empty;
    [Required, StringLength(200)]
    public string DisplayName { get; init; } = string.Empty;
}

public sealed class UserRoleRequest
{
    [Required]
    public string Role { get; init; } = string.Empty;
}

public sealed class UserStatusRequest
{
    [Required]
    public bool? IsActive { get; init; }
}

public sealed class ResetPasswordRequest
{
    [Required, StringLength(128, MinimumLength = 12)]
    public string NewPassword { get; init; } = string.Empty;
}

public sealed class BootstrapAdministratorRequest
{
    [Required, EmailAddress, StringLength(254)]
    public string Email { get; init; } = string.Empty;
    [Required, StringLength(200)]
    public string DisplayName { get; init; } = string.Empty;
    [Required, StringLength(128, MinimumLength = 12)]
    public string Password { get; init; } = string.Empty;
}

public sealed record UserResponse(Guid Id, string Email, string DisplayName, bool IsActive, IReadOnlyList<string> Roles);
public sealed record UserPage(IReadOnlyList<UserResponse> Items, int Page, int PageSize, int TotalCount);
public sealed record BootstrapResult(bool Created, Guid? UserId);

public enum SecurityError
{
    Validation, InvalidCredentials, NotFound, Conflict, LastAdministrator, Forbidden
}

public sealed record SecurityFailure(SecurityError Kind, string Code, string Message, IReadOnlyDictionary<string, string[]>? Errors = null);

public sealed record SecurityResult<T>(T? Value, SecurityFailure? Failure)
{
    public bool Succeeded => Failure is null;
    public static SecurityResult<T> Ok(T value) => new(value, null);
    public static SecurityResult<T> Fail(SecurityFailure failure) => new(default, failure);
}
