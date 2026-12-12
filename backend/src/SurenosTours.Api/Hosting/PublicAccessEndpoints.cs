using Microsoft.AspNetCore.Identity;
using SurenosTours.Infrastructure.Identity;
using SurenosTours.Application.Security;

namespace SurenosTours.Api.Hosting;

internal static class PublicAccessEndpoints
{
    public static void MapPublicAccess(this WebApplication app)
    {
        app.MapGet("/api/public/access", async (AcademicDemoAccess demo, UserManager<ApplicationUser> users, IConfiguration config) =>
        {
            object? credentials = null;
            if (demo.Enabled)
            {
                var user = await users.FindByEmailAsync(demo.Email);
                if (user is { IsActive: true, TwoFactorEnabled: false } && !await users.IsLockedOutAsync(user))
                {
                    var roles = await users.GetRolesAsync(user);
                    // Fail closed: never reveal a credential configured for an administrator.
                    if (roles.Count == 1 && roles[0] == SecurityRoles.Administrative)
                        credentials = new { email = demo.Email, password = demo.Password };
                }
            }
            var contacts = new List<object>();
            foreach (var (key, label, allowed) in new[] {
                ("Facebook", "Facebook", new[]{"facebook.com", "www.facebook.com"}),
                ("Instagram", "Instagram", new[]{"instagram.com", "www.instagram.com"}),
                ("WhatsApp", "WhatsApp", new[]{"wa.me", "api.whatsapp.com"}) })
            {
                if (Uri.TryCreate(config[$"Contact:{key}Url"], UriKind.Absolute, out var uri)
                    && uri.Scheme == "https" && string.IsNullOrEmpty(uri.UserInfo) && allowed.Contains(uri.Host))
                    contacts.Add(new { label, url = uri.AbsoluteUri });
            }
            return Results.Ok(new { demonstration = credentials, contacts });
        }).AllowAnonymous();
    }
}
