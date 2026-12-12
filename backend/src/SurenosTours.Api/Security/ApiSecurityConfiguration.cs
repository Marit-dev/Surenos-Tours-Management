using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using SurenosTours.Application.Security;
using SurenosTours.Infrastructure.Identity;

namespace SurenosTours.Api.Security;

internal static class ApiSecurityConfiguration
{
    public const string CsrfHeader = "X-CSRF-TOKEN";
    public const string LoginLimiter = "login";

    public static IServiceCollection AddApiSecurity(this IServiceCollection services, IHostEnvironment environment, IConfiguration configuration)
    {
        var development = environment.IsDevelopment();
        services.AddAuthentication(IdentityConstants.ApplicationScheme)
            .AddCookie(IdentityConstants.ApplicationScheme, options =>
            {
                options.Cookie.Name = development ? "SurenosTours.Session" : "__Host-SurenosTours.Session";
                options.Cookie.HttpOnly = true;
                options.Cookie.Path = "/";
                options.Cookie.IsEssential = true;
                options.Cookie.SecurePolicy = development ? CookieSecurePolicy.SameAsRequest : CookieSecurePolicy.Always;
                options.Cookie.SameSite = SameSiteMode.Strict;
                options.ExpireTimeSpan = TimeSpan.FromMinutes(30);
                options.SlidingExpiration = false;
                options.EventsType = typeof(SessionCookieEvents);
            });
        services.AddScoped<SessionCookieEvents>();
        services.AddAuthorization(options =>
        {
            foreach (var policy in new[] { SecurityPolicies.ManageUsers, SecurityPolicies.ReadAudit, SecurityPolicies.VoidFinancialMovements })
                options.AddPolicy(policy, rule => rule.RequireAuthenticatedUser().RequireRole(SecurityRoles.Administrator));
            foreach (var policy in new[] { SecurityPolicies.ManageOperations, SecurityPolicies.RecordFinancialMovements,
                         SecurityPolicies.ReadReports, SecurityPolicies.ManageAdministration })
                options.AddPolicy(policy, rule => rule.RequireAuthenticatedUser()
                    .RequireRole(SecurityRoles.Administrator, SecurityRoles.Administrative));
        });
        services.AddAntiforgery(options =>
        {
            options.HeaderName = CsrfHeader;
            options.Cookie.Name = development ? "SurenosTours.Csrf" : "__Host-SurenosTours.Csrf";
            options.Cookie.HttpOnly = true;
            options.Cookie.Path = "/";
            options.Cookie.IsEssential = true;
            options.Cookie.SameSite = SameSiteMode.Strict;
            options.Cookie.SecurePolicy = development ? CookieSecurePolicy.SameAsRequest : CookieSecurePolicy.Always;
        });
        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = 429;
            if (configuration.GetValue<bool>("Demo:Enabled") && configuration.GetValue<bool>("Demo:PublicAccessEnabled"))
            {
                var publicEmail = configuration["Demo:PublicEmail"]?.Trim() ?? "";
                bool Shared(HttpContext c) => c.User.Identity?.IsAuthenticated == true && string.Equals(c.User.FindFirst(System.Security.Claims.ClaimTypes.Email)?.Value, publicEmail, StringComparison.OrdinalIgnoreCase);
                bool Writing(HttpContext c) => Shared(c) && c.Request.Path.StartsWithSegments("/api") && !HttpMethods.IsGet(c.Request.Method) && !HttpMethods.IsHead(c.Request.Method);
                options.GlobalLimiter = PartitionedRateLimiter.CreateChained(
                    PartitionedRateLimiter.Create<HttpContext, string>(c => !c.Request.Path.StartsWithSegments("/api") || c.User.IsInRole(SecurityRoles.Administrator)
                        ? RateLimitPartition.GetNoLimiter("operator")
                        : RateLimitPartition.GetFixedWindowLimiter("demo-global", _ => new FixedWindowRateLimiterOptions { PermitLimit=600, Window=TimeSpan.FromMinutes(1), QueueLimit=0 })),
                    PartitionedRateLimiter.Create<HttpContext, string>(c => !Writing(c)
                        ? RateLimitPartition.GetNoLimiter("read")
                        : RateLimitPartition.GetFixedWindowLimiter("shared-writes-minute", _ => new FixedWindowRateLimiterOptions { PermitLimit=20, Window=TimeSpan.FromMinutes(1), QueueLimit=0 })),
                    PartitionedRateLimiter.Create<HttpContext, string>(c => !Writing(c)
                        ? RateLimitPartition.GetNoLimiter("read")
                        : RateLimitPartition.GetFixedWindowLimiter("shared-writes-hour", _ => new FixedWindowRateLimiterOptions { PermitLimit=120, Window=TimeSpan.FromHours(1), QueueLimit=0 })));
            }
            options.AddPolicy(LoginLimiter, context => RateLimitPartition.GetFixedWindowLimiter(
                context.Connection.RemoteIpAddress?.ToString() ?? "local",
                _ => new FixedWindowRateLimiterOptions
                {
                    PermitLimit = 10, Window = TimeSpan.FromMinutes(1),
                    QueueLimit = 0, AutoReplenishment = true
                }));
        });
        services.AddExceptionHandler<ApiExceptionHandler>();
        services.Configure<RouteHandlerOptions>(options => options.ThrowOnBadRequest = true);
        return services;
    }

    public static async Task WriteStatusProblemAsync(StatusCodeContext status)
    {
        var response = status.HttpContext.Response;
        if (!status.HttpContext.Request.Path.StartsWithSegments("/api")) return;
        var title = response.StatusCode switch
        {
            401 => "Se requiere una sesión válida.",
            403 => "Operación no permitida.",
            429 => "Demasiadas solicitudes. Intente más tarde.",
            404 => "No se encontró el recurso.",
            _ => "La solicitud no pudo completarse."
        };
        await response.WriteAsJsonAsync(new ProblemDetails
        {
            Status = response.StatusCode, Title = title,
            Extensions = { ["code"] = $"http_{response.StatusCode}" }
        }, options: (System.Text.Json.JsonSerializerOptions?)null, contentType: "application/problem+json", cancellationToken: status.HttpContext.RequestAborted);
    }
}
