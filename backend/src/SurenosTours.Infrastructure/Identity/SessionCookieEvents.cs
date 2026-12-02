using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.DependencyInjection;
using SurenosTours.Infrastructure.Persistence;

namespace SurenosTours.Infrastructure.Identity;

public sealed class SessionCookieEvents(IServiceProvider services, IOptions<IdentityOptions> options) : CookieAuthenticationEvents
{
    public override async Task ValidatePrincipal(CookieValidatePrincipalContext context)
    {
        var claims = options.Value.ClaimsIdentity;
        var idClaim = context.Principal?.FindFirstValue(claims.UserIdClaimType);
        var stamp = context.Principal?.FindFirstValue(claims.SecurityStampClaimType);
        if (!Guid.TryParse(idClaim, out var id) || string.IsNullOrEmpty(stamp))
        {
            await RejectAsync(context);
            return;
        }
        // Validate on every request: no security-stamp interval or stale activity cache.
        var database = services.GetRequiredService<ApplicationDbContext>();
        var user = await database.Users.AsNoTracking().Where(x => x.Id == id)
            .Select(x => new { x.IsActive, x.SecurityStamp, x.LockoutEnabled, x.LockoutEnd })
            .SingleOrDefaultAsync(context.HttpContext.RequestAborted);
        if (user is null || !user.IsActive || !string.Equals(stamp, user.SecurityStamp, StringComparison.Ordinal) ||
            (user.LockoutEnabled && user.LockoutEnd > DateTimeOffset.UtcNow))
            await RejectAsync(context);
    }

    private static async Task RejectAsync(CookieValidatePrincipalContext context)
    {
        context.RejectPrincipal();
        await context.HttpContext.SignOutAsync(IdentityConstants.ApplicationScheme);
    }

    public override Task RedirectToLogin(RedirectContext<CookieAuthenticationOptions> context)
    {
        context.Response.StatusCode = 401;
        return Task.CompletedTask;
    }

    public override Task RedirectToAccessDenied(RedirectContext<CookieAuthenticationOptions> context)
    {
        context.Response.StatusCode = 403;
        return Task.CompletedTask;
    }
}
