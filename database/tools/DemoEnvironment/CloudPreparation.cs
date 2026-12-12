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
    private static SqlConnectionStringBuilder AuthorizedConnection(IConfiguration config, string[] args)
    {
        var connection = new SqlConnectionStringBuilder(config.GetConnectionString("DefaultConnection") ?? throw new InvalidOperationException("Supply the connection externally."));
        var host = connection.DataSource.Replace("tcp:", "", StringComparison.OrdinalIgnoreCase).Split(',')[0];
        var azure = host.EndsWith(".database.windows.net", StringComparison.OrdinalIgnoreCase) && DemoDatabaseTarget.IsGeneratedDemoName(connection.InitialCatalog);
        var monster = args.Contains("--authorize-monster-db87223") && DemoDatabaseTarget.IsAuthorizedMonster(connection);
        if ((!azure && !monster) || connection.TrustServerCertificate || connection.Encrypt == SqlConnectionEncryptOption.Optional)
            throw new InvalidOperationException("Only an explicitly authorized academic database with certificate-validated TLS is allowed. Monster requires --authorize-monster-db87223 and its exact public host/database/login.");
        return connection;
    }

    public static async Task InspectAsync(string[] args)
    {
        var config = new ConfigurationBuilder().AddEnvironmentVariables().Build();
        var connection = AuthorizedConnection(config, args);
        await using var sql = new SqlConnection(connection.ConnectionString);
        await sql.OpenAsync();
        await using var transaction = (SqlTransaction)await sql.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
        await using (var probe = sql.CreateCommand())
        {
            probe.Transaction = transaction;
            probe.CommandText = """
                DECLARE @result int;
                EXEC @result=sys.sp_getapplock @Resource=N'SurenosTours.Operations', @LockMode='Exclusive', @LockOwner='Transaction', @LockTimeout=10000;
                IF @result < 0 THROW 51001, 'Academic deployment lock unavailable.', 1;
                CREATE TABLE #SurenosDeploymentProbe (Id int NOT NULL, Stamp rowversion NOT NULL);
                INSERT INTO #SurenosDeploymentProbe(Id) VALUES(1);
                DECLARE @before binary(8)=(SELECT Stamp FROM #SurenosDeploymentProbe);
                UPDATE #SurenosDeploymentProbe SET Id=2;
                IF @before=(SELECT Stamp FROM #SurenosDeploymentProbe) THROW 51002, 'Rowversion probe failed.', 1;
                """;
            await probe.ExecuteNonQueryAsync();
        }
        await transaction.RollbackAsync();
        await using var command = sql.CreateCommand();
        command.CommandText = "SELECT DB_NAME(),CAST(SERVERPROPERTY('ProductVersion') AS nvarchar(100)),COUNT_BIG(*) FROM sys.tables WHERE is_ms_shipped=0";
        await using var reader = await command.ExecuteReaderAsync();
        await reader.ReadAsync();
        if (reader.GetString(0) != connection.InitialCatalog) throw new InvalidOperationException("Effective database mismatch.");
        Console.WriteLine(System.Text.Json.JsonSerializer.Serialize(new { database=reader.GetString(0),version=reader.GetString(1),tables=reader.GetInt64(2),tlsValidated=true,serializable=true,operationsLock=true,rowversion=true }));
    }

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
            throw new InvalidOperationException("Supply a separate synthetic operator, display name and strong private password before preparing the academic database.");
        var connection = AuthorizedConnection(config, args);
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
        Console.WriteLine("Authorized academic schema and private operator account prepared. No local database or manifest was modified. Run the guarded API generator once; no public account was seeded automatically.");
    }
}
