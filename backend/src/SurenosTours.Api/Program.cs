using SurenosTours.Infrastructure;
using Microsoft.AspNetCore.DataProtection;
using SurenosTours.Api.Security;
using SurenosTours.Application.Security;
using SurenosTours.Application.Administration;
using SurenosTours.Api.Administration;
using SurenosTours.Api.Transport;
using SurenosTours.Application.Transport;
using SurenosTours.Application.Finance;
using SurenosTours.Api.Finance;
using SurenosTours.Application.Reporting;
using SurenosTours.Api.Reporting;
using SurenosTours.Api.Hosting;
using SurenosTours.Infrastructure.Persistence;
using SurenosTours.Infrastructure.Identity;

var initializeRoles = args.Contains("--initialize-security", StringComparer.Ordinal);
var bootstrapAdmin = args.Contains("--bootstrap-admin", StringComparer.Ordinal);
if (initializeRoles && bootstrapAdmin) throw new ArgumentException("Choose a single initialization mode.");
var builder = WebApplication.CreateBuilder(args.Where(x => x is not "--initialize-security" and not "--bootstrap-admin").ToArray());

builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddSecurityOpenApi(builder.Environment);
builder.Services.AddHealthChecks();
builder.Services.AddProblemDetails();
builder.Services.AddDataProtection().SetApplicationName("SurenosToursManagement");
builder.Services.AddApiSecurity(builder.Environment, builder.Configuration);
builder.AddProductionHosting();
builder.Services.AddScoped<DemoPreparation>();
builder.Services.AddScoped<CustomerCatalog>();
builder.Services.AddScoped<DriverCatalog>();
builder.Services.AddScoped<VehicleCatalog>();
builder.Services.AddScoped<TransportServices>();
builder.Services.AddScoped<FinancialManagement>();
builder.Services.AddScoped<ReportingQueries>();
builder.Services.ConfigureHttpJsonOptions(options => options.SerializerOptions.Converters.Add(new ExplicitOffsetConverter()));

var app = builder.Build();
app.Services.GetRequiredService<AcademicDemoAccess>().Validate();

// Explicit command modes only. Normal startup never migrates or bootstraps accounts.
if (initializeRoles || bootstrapAdmin)
{
    await using var scope = app.Services.CreateAsyncScope();
    var initializer = scope.ServiceProvider.GetRequiredService<ISecurityInitializer>();
    if (initializeRoles)
    {
        var result = await initializer.InitializeRolesAsync(CancellationToken.None);
        Console.WriteLine(result.Succeeded ? "Security roles initialized." : result.Failure!.Code);
        Environment.ExitCode = result.Succeeded ? 0 : 1;
    }
    else
    {
        var result = await initializer.BootstrapAdministratorAsync(new BootstrapAdministratorRequest
        {
            Email = builder.Configuration["Bootstrap:Email"] ?? string.Empty,
            DisplayName = builder.Configuration["Bootstrap:DisplayName"] ?? string.Empty,
            Password = builder.Configuration["Bootstrap:Password"] ?? string.Empty
        }, CancellationToken.None);
        Console.WriteLine(result.Succeeded
            ? result.Value!.Created ? "Initial administrator created." : "Administrator already exists; no credentials changed."
            : result.Failure!.Code);
        Environment.ExitCode = result.Succeeded ? 0 : 1;
    }
    return;
}

app.UseExceptionHandler();
app.UseStatusCodePages(ApiSecurityConfiguration.WriteStatusProblemAsync);
app.UseTrustedForwarding();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}
else
{
    app.UseHsts();
    // Render probes liveness over its private HTTP hop; no application data is exposed.
    app.UseWhen(context => context.Request.Path != "/health", branch => branch.UseHttpsRedirection());
}

app.UseProductionHosting();
app.UseRouting();
app.Use(async (context, next) =>
{
    if (context.Request.Path.StartsWithSegments("/api"))
    {
        context.Response.Headers.CacheControl = "no-store";
        context.Response.Headers.Pragma = "no-cache";
    }
    await next(context);
});
app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();
app.MapSecurityEndpoints();
app.MapCatalogEndpoints();
app.MapServiceEndpoints();
app.MapFinancialEndpoints();
app.MapReportingEndpoints();

// Liveness only: does not open a database connection.
app.MapHealthChecks("/health", new Microsoft.AspNetCore.Diagnostics.HealthChecks.HealthCheckOptions { Predicate = _ => false });
app.MapProductionHosting();
app.MapDemoPreparation();
app.MapPublicAccess();

app.Run();

public partial class Program;

