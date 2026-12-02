using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using SurenosTours.Application.Security;
using SurenosTours.Infrastructure.Persistence;

namespace SurenosTours.Infrastructure.Identity;

internal sealed class SecurityInitializer(
    ApplicationDbContext database,
    UserManager<ApplicationUser> users,
    RoleManager<IdentityRole<Guid>> roles,
    SecurityTransactions transactions) : ISecurityInitializer
{
    private async Task<IdentityResult> EnsureRolesAsync()
    {
        foreach (var name in new[] { SecurityRoles.Administrator, SecurityRoles.Administrative })
        {
            if (await roles.RoleExistsAsync(name)) continue;
            var result = await roles.CreateAsync(new IdentityRole<Guid>(name) { Id = Guid.NewGuid() });
            if (!result.Succeeded) return result;
        }
        return IdentityResult.Success;
    }

    public async Task<SecurityResult<bool>> InitializeRolesAsync(CancellationToken cancellationToken)
    {
        await using var transaction = await transactions.BeginAsync(cancellationToken);
        var result = await EnsureRolesAsync();
        if (!result.Succeeded) return SecurityResult<bool>.Fail(IdentityResults.Failure(result));
        await transaction.CommitAsync(cancellationToken);
        return SecurityResult<bool>.Ok(true);
    }

    public async Task<SecurityResult<BootstrapResult>> BootstrapAdministratorAsync(BootstrapAdministratorRequest request, CancellationToken cancellationToken)
    {
        await using var transaction = await transactions.BeginAsync(cancellationToken);
        var result = await EnsureRolesAsync();
        if (!result.Succeeded) return SecurityResult<BootstrapResult>.Fail(IdentityResults.Failure(result));
        // Never reset or silently promote an existing account, even when an administrator is inactive.
        if (await (from membership in database.UserRoles
                   join role in database.Roles on membership.RoleId equals role.Id
                   where role.NormalizedName == "ADMINISTRATOR"
                   select membership.UserId).AnyAsync(cancellationToken))
        {
            await transaction.CommitAsync(cancellationToken);
            return SecurityResult<BootstrapResult>.Ok(new(false, null));
        }
        if (SecurityValidation.Validate(request) is { } validation) return SecurityResult<BootstrapResult>.Fail(validation);
        var user = new ApplicationUser
        {
            Id = Guid.NewGuid(), Email = request.Email.Trim(), UserName = request.Email.Trim(),
            DisplayName = request.DisplayName.Trim(), IsActive = true
        };
        result = await users.CreateAsync(user, request.Password);
        if (!result.Succeeded) return SecurityResult<BootstrapResult>.Fail(IdentityResults.Failure(result));
        result = await users.AddToRoleAsync(user, SecurityRoles.Administrator);
        if (!result.Succeeded) return SecurityResult<BootstrapResult>.Fail(IdentityResults.Failure(result));
        await transactions.AuditAsync("AdministratorBootstrapped", user.Id, null, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return SecurityResult<BootstrapResult>.Ok(new(true, user.Id));
    }
}
