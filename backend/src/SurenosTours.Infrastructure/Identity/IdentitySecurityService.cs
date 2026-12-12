using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using SurenosTours.Application.Security;
using SurenosTours.Infrastructure.Persistence;

namespace SurenosTours.Infrastructure.Identity;

internal sealed class IdentitySecurityService(
    ApplicationDbContext database,
    UserManager<ApplicationUser> users,
    SignInManager<ApplicationUser> signIn,
    SecurityTransactions transactions,
    UnknownPasswordVerifier unknownPasswords,
    IHttpContextAccessor httpContext,
    AcademicDemoAccess demoAccess) : IAccountAccess, IUserAdministration
{
    private async Task<UserResponse> DescribeAsync(ApplicationUser user) =>
        new(user.Id, user.Email ?? string.Empty, user.DisplayName, user.IsActive,
            (await users.GetRolesAsync(user)).Order(StringComparer.Ordinal).ToArray());

    private async Task<bool> IsActiveAdministratorAsync(Guid userId, CancellationToken cancellationToken) =>
        await (from user in database.Users
               join membership in database.UserRoles on user.Id equals membership.UserId
               join role in database.Roles on membership.RoleId equals role.Id
               where user.Id == userId && user.IsActive && role.NormalizedName == "ADMINISTRATOR"
               select user.Id).AnyAsync(cancellationToken);

    private async Task<bool> IsLastActiveAdministratorAsync(ApplicationUser user, CancellationToken cancellationToken)
    {
        if (!user.IsActive || !await users.IsInRoleAsync(user, SecurityRoles.Administrator)) return false;
        var count = await (from candidate in database.Users
                           join membership in database.UserRoles on candidate.Id equals membership.UserId
                           join role in database.Roles on membership.RoleId equals role.Id
                           where candidate.IsActive && role.NormalizedName == "ADMINISTRATOR"
                           select candidate.Id).Distinct().CountAsync(cancellationToken);
        return count <= 1;
    }

    public async Task<SecurityResult<UserResponse>> LoginAsync(LoginRequest request, CancellationToken cancellationToken)
    {
        if (SecurityValidation.Validate(request) is { } validation) return SecurityResult<UserResponse>.Fail(validation);
        await using var transaction = await transactions.BeginAsync(cancellationToken);
        var user = await users.FindByEmailAsync(request.Email.Trim());
        if (user is null || !user.IsActive || user.TwoFactorEnabled)
        {
            unknownPasswords.Verify(request.Password);
            await transaction.CommitAsync(cancellationToken);
            return SecurityResult<UserResponse>.Fail(IdentityResults.InvalidCredentials);
        }

        var wasLocked = user.LockoutEnabled && user.LockoutEnd > DateTimeOffset.UtcNow;
        var result = await signIn.CheckPasswordSignInAsync(user, request.Password, lockoutOnFailure: !demoAccess.IsShared(user));
        if (result.IsLockedOut && !wasLocked)
        {
            var revoked = await users.UpdateSecurityStampAsync(user);
            if (!revoked.Succeeded) throw new InvalidOperationException("The security state could not be persisted.");
            await transactions.AuditAsync("UserLockedOut", user.Id, null, cancellationToken);
        }
        // Commit failed access counters/lockout as well as successful counter resets.
        await transaction.CommitAsync(cancellationToken);
        if (!result.Succeeded) return SecurityResult<UserResponse>.Fail(IdentityResults.InvalidCredentials);

        await signIn.SignInAsync(user, new AuthenticationProperties
        {
            IsPersistent = false,
            AllowRefresh = false
        });
        return SecurityResult<UserResponse>.Ok(await DescribeAsync(user));
    }

    public async Task<SecurityResult<UserResponse>> GetCurrentUserAsync(Guid userId, CancellationToken cancellationToken)
    {
        var user = await database.Users.AsNoTracking().SingleOrDefaultAsync(x => x.Id == userId, cancellationToken);
        return user is null || !user.IsActive
            ? SecurityResult<UserResponse>.Fail(IdentityResults.InvalidCredentials)
            : SecurityResult<UserResponse>.Ok(await DescribeAsync(user));
    }

    public async Task<SecurityResult<bool>> LogoutAsync(Guid userId, CancellationToken cancellationToken)
    {
        await using var transaction = await transactions.BeginAsync(cancellationToken);
        var user = await users.FindByIdAsync(userId.ToString());
        if (user is null || !user.IsActive) return SecurityResult<bool>.Fail(IdentityResults.InvalidCredentials);
        // A shared visitor must not sign out every other visitor by closing their own session.
        if (!demoAccess.IsShared(user))
        {
            var result = await users.UpdateSecurityStampAsync(user);
            if (!result.Succeeded) return SecurityResult<bool>.Fail(IdentityResults.Failure(result));
        }
        await transactions.AuditAsync("UserSignedOut", user.Id, userId, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        await httpContext.HttpContext!.SignOutAsync(IdentityConstants.ApplicationScheme);
        return SecurityResult<bool>.Ok(true);
    }

    public async Task<SecurityResult<bool>> ChangePasswordAsync(Guid userId, ChangePasswordRequest request, CancellationToken cancellationToken)
    {
        if (SecurityValidation.Validate(request) is { } validation) return SecurityResult<bool>.Fail(validation);
        await using var transaction = await transactions.BeginAsync(cancellationToken);
        var user = await users.FindByIdAsync(userId.ToString());
        if (user is null || !user.IsActive) return SecurityResult<bool>.Fail(IdentityResults.InvalidCredentials);
        if (demoAccess.IsShared(user)) return SecurityResult<bool>.Fail(AcademicDemoAccess.Protected);
        var result = await users.ChangePasswordAsync(user, request.CurrentPassword, request.NewPassword);
        if (!result.Succeeded) return SecurityResult<bool>.Fail(IdentityResults.Failure(result));
        result = await users.UpdateSecurityStampAsync(user);
        if (!result.Succeeded) return SecurityResult<bool>.Fail(IdentityResults.Failure(result));
        await transactions.AuditAsync("UserPasswordChanged", user.Id, userId, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        await httpContext.HttpContext!.SignOutAsync(IdentityConstants.ApplicationScheme);
        return SecurityResult<bool>.Ok(true);
    }

    public async Task<SecurityResult<UserPage>> ListAsync(int page, int pageSize, CancellationToken cancellationToken, string? search = null, bool? isActive = null)
    {
        if (page < 1 || pageSize is < 1 or > 100 || page > 100000)
            return SecurityResult<UserPage>.Fail(new(SecurityError.Validation, "invalid_pagination", "Paginación no válida."));
        search = search?.Trim();
        if (search?.Length > 254)
            return SecurityResult<UserPage>.Fail(new(SecurityError.Validation, "validation_failed", "La búsqueda no puede superar 254 caracteres."));
        var query = database.Users.AsNoTracking();
        if (!string.IsNullOrEmpty(search))
            query = query.Where(x => x.DisplayName.Contains(search) || (x.Email != null && x.Email.Contains(search)));
        if (isActive.HasValue) query = query.Where(x => x.IsActive == isActive.Value);
        var total = await query.CountAsync(cancellationToken);
        var found = await query.OrderBy(x => x.Email).ThenBy(x => x.Id)
            .Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(cancellationToken);
        var ids = found.Select(x => x.Id).ToArray();
        var memberships = await (from membership in database.UserRoles
                                 join role in database.Roles on membership.RoleId equals role.Id
                                 where ids.Contains(membership.UserId)
                                 select new { membership.UserId, role.Name }).ToListAsync(cancellationToken);
        var rows = found.Select(user => new UserResponse(user.Id, user.Email ?? string.Empty, user.DisplayName,
            user.IsActive, memberships.Where(x => x.UserId == user.Id).Select(x => x.Name!)
                .Order(StringComparer.Ordinal).ToArray())).ToArray();
        return SecurityResult<UserPage>.Ok(new(rows, page, pageSize, total));
    }

    public async Task<SecurityResult<UserResponse>> GetAsync(Guid userId, CancellationToken cancellationToken)
    {
        var user = await database.Users.AsNoTracking().SingleOrDefaultAsync(x => x.Id == userId, cancellationToken);
        return user is null ? SecurityResult<UserResponse>.Fail(IdentityResults.NotFound)
            : SecurityResult<UserResponse>.Ok(await DescribeAsync(user));
    }

    public async Task<SecurityResult<UserResponse>> CreateAsync(Guid actorId, CreateUserRequest request, CancellationToken cancellationToken)
    {
        if (SecurityValidation.Validate(request) is { } validation) return SecurityResult<UserResponse>.Fail(validation);
        if (!SecurityRoles.IsSupported(request.Role)) return SecurityResult<UserResponse>.Fail(IdentityResults.InvalidRole);
        await using var transaction = await transactions.BeginAsync(cancellationToken);
        if (!await IsActiveAdministratorAsync(actorId, cancellationToken)) return SecurityResult<UserResponse>.Fail(IdentityResults.Forbidden);
        if (!await database.Roles.AnyAsync(x => x.Name == request.Role, cancellationToken))
            return SecurityResult<UserResponse>.Fail(new(SecurityError.Conflict, "roles_not_initialized", "Inicialice los roles antes de crear usuarios."));
        var user = new ApplicationUser
        {
            Id = Guid.NewGuid(), Email = request.Email.Trim(), UserName = request.Email.Trim(),
            DisplayName = request.DisplayName.Trim(), IsActive = true
        };
        var result = await users.CreateAsync(user, request.Password);
        if (!result.Succeeded) return SecurityResult<UserResponse>.Fail(IdentityResults.Failure(result));
        if (demoAccess.IsShared(user))
        {
            if (request.Role != SecurityRoles.Administrative) return SecurityResult<UserResponse>.Fail(AcademicDemoAccess.Protected);
            result = await users.SetLockoutEnabledAsync(user, false);
            if (!result.Succeeded) return SecurityResult<UserResponse>.Fail(IdentityResults.Failure(result));
        }
        result = await users.AddToRoleAsync(user, request.Role);
        if (!result.Succeeded) return SecurityResult<UserResponse>.Fail(IdentityResults.Failure(result));
        await transactions.AuditAsync("UserCreated", user.Id, actorId, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return SecurityResult<UserResponse>.Ok(await DescribeAsync(user));
    }

    public async Task<SecurityResult<UserResponse>> UpdateAsync(Guid actorId, Guid userId, UpdateUserRequest request, CancellationToken cancellationToken)
    {
        if (SecurityValidation.Validate(request) is { } validation) return SecurityResult<UserResponse>.Fail(validation);
        await using var transaction = await transactions.BeginAsync(cancellationToken);
        if (!await IsActiveAdministratorAsync(actorId, cancellationToken)) return SecurityResult<UserResponse>.Fail(IdentityResults.Forbidden);
        var user = await users.FindByIdAsync(userId.ToString());
        if (user is null) return SecurityResult<UserResponse>.Fail(IdentityResults.NotFound);
        if (demoAccess.IsShared(user) || (demoAccess.Enabled && string.Equals(request.Email.Trim(), demoAccess.Email, StringComparison.OrdinalIgnoreCase)))
            return SecurityResult<UserResponse>.Fail(AcademicDemoAccess.Protected);
        user.DisplayName = request.DisplayName.Trim();
        var result = await users.SetEmailAsync(user, request.Email.Trim());
        if (!result.Succeeded) return SecurityResult<UserResponse>.Fail(IdentityResults.Failure(result));
        result = await users.SetUserNameAsync(user, request.Email.Trim());
        if (!result.Succeeded) return SecurityResult<UserResponse>.Fail(IdentityResults.Failure(result));
        result = await users.UpdateSecurityStampAsync(user);
        if (!result.Succeeded) return SecurityResult<UserResponse>.Fail(IdentityResults.Failure(result));
        await transactions.AuditAsync("UserUpdated", user.Id, actorId, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return SecurityResult<UserResponse>.Ok(await DescribeAsync(user));
    }

    public async Task<SecurityResult<bool>> SetStatusAsync(Guid actorId, Guid userId, UserStatusRequest request, CancellationToken cancellationToken)
    {
        if (SecurityValidation.Validate(request) is { } validation) return SecurityResult<bool>.Fail(validation);
        await using var transaction = await transactions.BeginAsync(cancellationToken);
        if (!await IsActiveAdministratorAsync(actorId, cancellationToken)) return SecurityResult<bool>.Fail(IdentityResults.Forbidden);
        var user = await users.FindByIdAsync(userId.ToString());
        if (user is null) return SecurityResult<bool>.Fail(IdentityResults.NotFound);
        if (demoAccess.IsShared(user)) return SecurityResult<bool>.Fail(AcademicDemoAccess.Protected);
        if (!request.IsActive!.Value && await IsLastActiveAdministratorAsync(user, cancellationToken))
            return SecurityResult<bool>.Fail(IdentityResults.LastAdministrator);
        if (user.IsActive == request.IsActive) return SecurityResult<bool>.Ok(true);
        user.IsActive = request.IsActive.Value;
        var result = await users.UpdateSecurityStampAsync(user);
        if (!result.Succeeded) return SecurityResult<bool>.Fail(IdentityResults.Failure(result));
        await transactions.AuditAsync(user.IsActive ? "UserActivated" : "UserDeactivated", user.Id, actorId, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return SecurityResult<bool>.Ok(true);
    }

    public async Task<SecurityResult<bool>> SetRoleAsync(Guid actorId, Guid userId, UserRoleRequest request, CancellationToken cancellationToken)
    {
        if (SecurityValidation.Validate(request) is { } validation) return SecurityResult<bool>.Fail(validation);
        if (!SecurityRoles.IsSupported(request.Role)) return SecurityResult<bool>.Fail(IdentityResults.InvalidRole);
        await using var transaction = await transactions.BeginAsync(cancellationToken);
        if (!await IsActiveAdministratorAsync(actorId, cancellationToken)) return SecurityResult<bool>.Fail(IdentityResults.Forbidden);
        var user = await users.FindByIdAsync(userId.ToString());
        if (user is null) return SecurityResult<bool>.Fail(IdentityResults.NotFound);
        if (demoAccess.IsShared(user)) return SecurityResult<bool>.Fail(AcademicDemoAccess.Protected);
        if (request.Role != SecurityRoles.Administrator && await IsLastActiveAdministratorAsync(user, cancellationToken))
            return SecurityResult<bool>.Fail(IdentityResults.LastAdministrator);
        var currentRoles = await users.GetRolesAsync(user);
        if (currentRoles.Count == 1 && currentRoles[0] == request.Role) return SecurityResult<bool>.Ok(true);
        var result = await users.RemoveFromRolesAsync(user, currentRoles);
        if (!result.Succeeded) return SecurityResult<bool>.Fail(IdentityResults.Failure(result));
        result = await users.AddToRoleAsync(user, request.Role);
        if (!result.Succeeded) return SecurityResult<bool>.Fail(IdentityResults.Failure(result));
        result = await users.UpdateSecurityStampAsync(user);
        if (!result.Succeeded) return SecurityResult<bool>.Fail(IdentityResults.Failure(result));
        await transactions.AuditAsync("UserRoleChanged", user.Id, actorId, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return SecurityResult<bool>.Ok(true);
    }

    public async Task<SecurityResult<bool>> ResetPasswordAsync(Guid actorId, Guid userId, ResetPasswordRequest request, CancellationToken cancellationToken)
    {
        if (SecurityValidation.Validate(request) is { } validation) return SecurityResult<bool>.Fail(validation);
        await using var transaction = await transactions.BeginAsync(cancellationToken);
        if (!await IsActiveAdministratorAsync(actorId, cancellationToken)) return SecurityResult<bool>.Fail(IdentityResults.Forbidden);
        var user = await users.FindByIdAsync(userId.ToString());
        if (user is null) return SecurityResult<bool>.Fail(IdentityResults.NotFound);
        if (demoAccess.IsShared(user)) return SecurityResult<bool>.Fail(AcademicDemoAccess.Protected);
        // The reset token stays in process memory and is never returned, logged or persisted.
        var token = await users.GeneratePasswordResetTokenAsync(user);
        var result = await users.ResetPasswordAsync(user, token, request.NewPassword);
        if (!result.Succeeded) return SecurityResult<bool>.Fail(IdentityResults.Failure(result));
        result = await users.UpdateSecurityStampAsync(user);
        if (!result.Succeeded) return SecurityResult<bool>.Fail(IdentityResults.Failure(result));
        await transactions.AuditAsync("UserPasswordReset", user.Id, actorId, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return SecurityResult<bool>.Ok(true);
    }
}
