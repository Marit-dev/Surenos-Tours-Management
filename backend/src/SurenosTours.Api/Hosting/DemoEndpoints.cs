using System.Security.Claims;
using SurenosTours.Application.Security;
using SurenosTours.Api.Security;
using SurenosTours.Infrastructure.Persistence;

namespace SurenosTours.Api.Hosting;

internal static class DemoEndpoints
{
    public static void MapDemoPreparation(this WebApplication app)
    {
        if (!app.Configuration.GetValue<bool>("Demo:Enabled")) return;
        var expected = app.Configuration["Demo:DatabaseName"] ?? "";
        if (!Guid.TryParse(app.Configuration["Demo:InstanceId"], out var instance)) throw new InvalidOperationException("Configure a unique demo instance identifier.");
        var group = app.MapGroup("/api/demo").RequireAuthorization(SecurityPolicies.ManageUsers).AddEndpointFilter<CsrfFilter>();
        group.MapGet("/identity", async (DemoPreparation guard, CancellationToken ct) =>
            await guard.MatchesAsync(expected, ct) ? Results.Ok(new { instanceId = instance, databaseName = expected, syntheticOnly = true }) : Results.Conflict());
        group.MapPost("/seed-claim", async (DemoPreparation guard, HttpContext context, CancellationToken ct) =>
            await guard.ClaimAsync(instance, Guid.Parse(context.User.FindFirstValue(ClaimTypes.NameIdentifier)!), expected, ct)
                ? Results.Ok(new { claimed = true }) : Results.Conflict());
    }
}
