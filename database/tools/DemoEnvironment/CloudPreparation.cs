using Microsoft.AspNetCore.Identity;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using SurenosTours.Application.Security;
using SurenosTours.Infrastructure;
using SurenosTours.Infrastructure.Persistence;

internal static class CloudPreparation
{
    public static async Task RunAsync(string[] args)
    {
        if (!args.Contains("--authorize-demo")) throw new InvalidOperationException("Explicit --authorize-demo is required.");
        var config = new ConfigurationBuilder().AddEnvironmentVariables().Build();
        var email = config["Bootstrap:Email"] ?? "";
        var password = config["Bootstrap:Password"] ?? "";
        if (!System.Text.RegularExpressions.Regex.IsMatch(email, "^[A-Za-z0-9._+-]+@example\\.test$")
            || string.Equals(email, config["Demo:PublicEmail"], StringComparison.OrdinalIgnoreCase)
            || string.IsNullOrWhiteSpace(config["Bootstrap:DisplayName"]) || password.Length is < 12 or > 128
            || !password.Any(char.IsUpper) || !password.Any(char.IsLower) || !password.Any(char.IsDigit)
            || !password.Any(c => !char.IsLetterOrDigit(c)))
            throw new InvalidOperationException("Supply a separate synthetic operator, display name and strong private password before preparing Azure SQL.");
        var connection = new SqlConnectionStringBuilder(config.GetConnectionString("DefaultConnection") ?? throw new InvalidOperationException("Supply the cloud connection externally."));
        var host = connection.DataSource.Replace("tcp:", "", StringComparison.OrdinalIgnoreCase).Split(',')[0];
        if (!host.EndsWith(".database.windows.net", StringComparison.OrdinalIgnoreCase) || connection.TrustServerCertificate
            || string.Equals(connection.Encrypt.ToString(), "Optional", StringComparison.OrdinalIgnoreCase)
            || !System.Text.RegularExpressions.Regex.IsMatch(connection.InitialCatalog, "^SurenosTours_Demo_[0-9a-f]{32}$"))
            throw new InvalidOperationException("Use only a new SurenosTours_Demo_GUID Azure SQL database with certificate-validated encryption.");
        await using(var sql = new SqlConnection(connection.ConnectionString))
        {
            await sql.OpenAsync();
            await using var command = sql.CreateCommand();
            command.CommandText = "SELECT COUNT_BIG(*) FROM sys.tables WHERE is_ms_shipped=0";
            if (Convert.ToInt64(await command.ExecuteScalarAsync()) != 0)
                throw new InvalidOperationException("Refusing an existing schema. Create a new free demo database; never clear or reuse the current one.");
        }
        var services = new ServiceCollection();
        services.AddLogging(); services.AddDataProtection(); services.AddAuthentication().AddCookie(IdentityConstants.ApplicationScheme); services.AddInfrastructure(config);
        await using var provider = services.BuildServiceProvider(); await using var scope = provider.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        await db.Database.MigrateAsync();
        var result = await scope.ServiceProvider.GetRequiredService<ISecurityInitializer>().BootstrapAdministratorAsync(new BootstrapAdministratorRequest
        {
            DisplayName = config["Bootstrap:DisplayName"] ?? "",
            Email = config["Bootstrap:Email"] ?? "",
            Password = config["Bootstrap:Password"] ?? ""
        }, default);
        if (!result.Succeeded) throw new InvalidOperationException("Cloud bootstrap rejected: " + result.Failure!.Code);
        Console.WriteLine("New Azure SQL demo schema and private operator account prepared. No local database or manifest was modified. Run the guarded API generator once; no public account was seeded automatically.");
    }
}
