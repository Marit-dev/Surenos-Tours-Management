using System.Net;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using SurenosTours.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace SurenosTours.Api.Hosting;

internal static class ProductionHosting
{
    public static void AddProductionHosting(this WebApplicationBuilder builder)
    {
        var keys = builder.Configuration["DataProtection:KeysPath"];
        if (!string.IsNullOrWhiteSpace(keys))
        {
            var protection = builder.Services.AddDataProtection().PersistKeysToFileSystem(new DirectoryInfo(Path.GetFullPath(keys)));
            if (OperatingSystem.IsWindows()) protection.ProtectKeysWithDpapi();
        }
        builder.Services.Configure<ForwardedHeadersOptions>(options =>
            {
                var proxies = builder.Configuration.GetSection("ReverseProxy:KnownProxies").Get<string[]>() ?? [];
                var networks = builder.Configuration.GetSection("ReverseProxy:KnownNetworks").Get<string[]>() ?? [];
                if (proxies.Length == 0 && networks.Length == 0) return;
                options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
                options.ForwardLimit = 1;
                options.RequireHeaderSymmetry = true;
                options.KnownProxies.Clear();
                options.KnownIPNetworks.Clear();
                foreach (var value in proxies) options.KnownProxies.Add(IPAddress.Parse(value));
                foreach (var value in networks)
                {
                    var network = System.Net.IPNetwork.Parse(value);
                    if (network.PrefixLength == 0) throw new InvalidOperationException("Do not trust every network as a reverse proxy.");
                    options.KnownIPNetworks.Add(network);
                }
            });
        builder.Services.AddHealthChecks().AddCheck<DatabaseReadiness>("database", tags: ["ready"]);
        builder.Services.Configure<RouteOptions>(options => options.ConstraintMap["spa"] = typeof(SpaPathConstraint));
    }

    public static void UseTrustedForwarding(this WebApplication app)
    {
        if (app.Configuration.GetValue<bool>("ReverseProxy:RenderHttpsOnly"))
        {
            // Render enforces HTTPS at its public edge and forwards over internal HTTP.
            // Its ingress IPs rotate and its forwarded header lists are asymmetric.
            // Use the documented fixed public scheme only for this explicit deployment;
            // never trust caller-supplied scheme, host or client-IP headers in this mode.
            const string publicHost = "surenos-tours-management.onrender.com";
            if (!app.Environment.IsProduction() || app.Configuration["RENDER"] != "true"
                || app.Configuration["RENDER_SERVICE_ID"] != "srv-dcejh9nf3r2c73culr5g"
                || app.Configuration["RENDER_EXTERNAL_HOSTNAME"] != publicHost
                || app.Configuration.GetValue<bool>("ASPNETCORE_FORWARDEDHEADERS_ENABLED")
                || app.Configuration.GetValue<bool>("DOTNET_FORWARDEDHEADERS_ENABLED")
                || app.Configuration.GetValue<bool>("ForwardedHeaders_Enabled"))
                throw new InvalidOperationException("RenderHttpsOnly requires the authorized Render HTTPS service and global forwarded-header trust must be disabled.");
            app.Use(async (context, next) =>
            {
                // Health probes use the internal hostname and expose no application data.
                if (context.Request.Path != "/health"
                    && (!string.Equals(context.Request.Host.Host, publicHost, StringComparison.OrdinalIgnoreCase)
                        || context.Request.Host.Port is not (null or 443)))
                {
                    context.Response.StatusCode = StatusCodes.Status400BadRequest;
                    return;
                }
                context.Request.Scheme = "https";
                await next(context);
            });
            return;
        }
        if (app.Configuration.GetValue<bool>("ReverseProxy:LogPeer"))
        {
            var reported = 0;
            app.Use(async (context, next) =>
            {
                // Setup only: observe the transport peer, never trust a header automatically.
                // Do not log request paths, header values, cookies, credentials or tokens.
                if (context.Request.Path != "/health" && context.Request.Path != "/health/ready"
                    && context.Request.Headers.ContainsKey("X-Forwarded-Proto")
                    && Interlocked.Exchange(ref reported, 1) == 0)
                    app.Logger.LogWarning("Proxy setup: immediate transport peer {Peer}. Confirm the ingress before adding it to KnownProxies; disable ReverseProxy:LogPeer afterwards.", context.Connection.RemoteIpAddress);
                await next(context);
            });
        }
        if (app.Configuration.GetSection("ReverseProxy:KnownProxies").GetChildren().Any()
            || app.Configuration.GetSection("ReverseProxy:KnownNetworks").GetChildren().Any()) app.UseForwardedHeaders();
    }

    public static void UseProductionHosting(this WebApplication app)
    {
        if (!app.Environment.IsDevelopment()) app.Use(async (context, next) =>
        {
            context.Response.Headers.XContentTypeOptions = "nosniff";
            context.Response.Headers.XFrameOptions = "DENY";
            context.Response.Headers["Referrer-Policy"] = "strict-origin-when-cross-origin";
            context.Response.Headers.ContentSecurityPolicy = "default-src 'self'; script-src 'self'; style-src 'self' 'unsafe-inline'; img-src 'self' data:; font-src 'self'; connect-src 'self'; frame-ancestors 'none'; base-uri 'self'; form-action 'self'";
            await next(context);
        });
        // Never serve a static file below /api, even if one is copied there accidentally.
        app.UseWhen(context => !context.Request.Path.StartsWithSegments("/api"), branch => branch.UseStaticFiles(new StaticFileOptions
        {
            OnPrepareResponse = context => context.Context.Response.Headers.CacheControl =
                context.File.Name == "index.html" ? "no-cache" : "public,max-age=3600"
        }));
    }

    public static void MapProductionHosting(this WebApplication app)
    {
        app.MapHealthChecks("/health/ready", new HealthCheckOptions { Predicate = check => check.Tags.Contains("ready") });
        // Excluding API paths at route matching preserves both 404 and existing 405 responses.
        if (File.Exists(Path.Combine(app.Environment.WebRootPath ?? Path.Combine(app.Environment.ContentRootPath, "wwwroot"), "index.html")))
            app.MapFallbackToFile("{*path:nonfile:spa}", "index.html");
    }
}

internal sealed class SpaPathConstraint : IRouteConstraint
{
    public bool Match(HttpContext? httpContext, IRouter? route, string routeKey, RouteValueDictionary values, RouteDirection routeDirection) =>
        httpContext is not null && !httpContext.Request.Path.StartsWithSegments("/api");
}

internal sealed class DatabaseReadiness(ApplicationDbContext database) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        try { return await database.Database.CanConnectAsync(cancellationToken) ? HealthCheckResult.Healthy() : HealthCheckResult.Unhealthy(); }
        catch { return HealthCheckResult.Unhealthy(); }
    }
}
