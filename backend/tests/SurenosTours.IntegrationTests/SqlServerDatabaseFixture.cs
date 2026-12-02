using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using SurenosTours.Infrastructure.Persistence;
using Xunit;

namespace SurenosTours.IntegrationTests;

public sealed class SqlServerFactAttribute : FactAttribute
{
    public SqlServerFactAttribute()
    {
        if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("SURENOS_TEST_SQLSERVER")))
            Skip = "Set SURENOS_TEST_SQLSERVER explicitly to run against an isolated SQL Server database.";
    }
}

public sealed class SqlServerDatabaseFixture : IAsyncLifetime
{
    private readonly string _databaseName = "SurenosTours_Phase02Tests_" + Guid.NewGuid().ToString("N");
    private string? _masterConnection;
    private string? _databaseConnection;
    private bool _created;
    public string ConnectionString => _databaseConnection ?? throw new InvalidOperationException("SQL fixture is not initialized.");

    public ApplicationDbContext CreateContext() => new(new DbContextOptionsBuilder<ApplicationDbContext>()
        .UseSqlServer(_databaseConnection ?? throw new InvalidOperationException("SQL fixture is not initialized.")).Options);

    public async Task InitializeAsync()
    {
        var configured = Environment.GetEnvironmentVariable("SURENOS_TEST_SQLSERVER");
        if (string.IsNullOrWhiteSpace(configured)) return;

        var connection = new SqlConnectionStringBuilder(configured);
        if (!string.Equals(connection.InitialCatalog, "master", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("The opt-in test connection must explicitly target master.");
        _masterConnection = connection.ConnectionString;
        await using var master = new SqlConnection(_masterConnection);
        await master.OpenAsync();
        // Generated name only; CREATE fails rather than reusing any existing database.
        await using var command = master.CreateCommand();
        command.CommandText = $"CREATE DATABASE [{_databaseName}]";
        await command.ExecuteNonQueryAsync();
        _created = true;
        connection.InitialCatalog = _databaseName;
        _databaseConnection = connection.ConnectionString;

        try
        {
            await using var context = CreateContext();
            await context.Database.MigrateAsync();
        }
        catch
        {
            await DisposeAsync();
            throw;
        }
    }

    public async Task DisposeAsync()
    {
        if (!_created) return;
        if (!_databaseName.StartsWith("SurenosTours_Phase02Tests_", StringComparison.Ordinal) ||
            !Guid.TryParseExact(_databaseName["SurenosTours_Phase02Tests_".Length..], "N", out _))
            throw new InvalidOperationException("Refusing cleanup outside the generated test database.");
        SqlConnection.ClearAllPools();
        await using var master = new SqlConnection(_masterConnection);
        await master.OpenAsync();
        await using var command = master.CreateCommand();
        command.CommandText = $"ALTER DATABASE [{_databaseName}] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE [{_databaseName}]";
        await command.ExecuteNonQueryAsync();
        _created = false;
    }
}
