namespace SurenosTours.Application.Security;

public interface IAccountAccess
{
    Task<SecurityResult<UserResponse>> LoginAsync(LoginRequest request, CancellationToken cancellationToken);
    Task<SecurityResult<UserResponse>> GetCurrentUserAsync(Guid userId, CancellationToken cancellationToken);
    Task<SecurityResult<bool>> LogoutAsync(Guid userId, CancellationToken cancellationToken);
    Task<SecurityResult<bool>> ChangePasswordAsync(Guid userId, ChangePasswordRequest request, CancellationToken cancellationToken);
}

public interface IUserAdministration
{
    Task<SecurityResult<UserPage>> ListAsync(int page, int pageSize, CancellationToken cancellationToken, string? search = null, bool? isActive = null);
    Task<SecurityResult<UserResponse>> GetAsync(Guid userId, CancellationToken cancellationToken);
    Task<SecurityResult<UserResponse>> CreateAsync(Guid actorId, CreateUserRequest request, CancellationToken cancellationToken);
    Task<SecurityResult<UserResponse>> UpdateAsync(Guid actorId, Guid userId, UpdateUserRequest request, CancellationToken cancellationToken);
    Task<SecurityResult<bool>> SetStatusAsync(Guid actorId, Guid userId, UserStatusRequest request, CancellationToken cancellationToken);
    Task<SecurityResult<bool>> SetRoleAsync(Guid actorId, Guid userId, UserRoleRequest request, CancellationToken cancellationToken);
    Task<SecurityResult<bool>> ResetPasswordAsync(Guid actorId, Guid userId, ResetPasswordRequest request, CancellationToken cancellationToken);
}

public interface ISecurityInitializer
{
    Task<SecurityResult<bool>> InitializeRolesAsync(CancellationToken cancellationToken);
    Task<SecurityResult<BootstrapResult>> BootstrapAdministratorAsync(BootstrapAdministratorRequest request, CancellationToken cancellationToken);
}
