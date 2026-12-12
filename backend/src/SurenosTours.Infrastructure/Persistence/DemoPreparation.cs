using System.Data;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using SurenosTours.Domain.Entities;

namespace SurenosTours.Infrastructure.Persistence;

// Deployment-only guard. No schema changes, generated passwords or business-rule bypasses.
public sealed class DemoPreparation(ApplicationDbContext database)
{
    public async Task<bool> MatchesAsync(string expectedDatabase, CancellationToken ct)
    {
        if (!DemoDatabaseTarget.IsGeneratedDemoName(expectedDatabase)
            && (expectedDatabase != DemoDatabaseTarget.MonsterDatabase
                || !DemoDatabaseTarget.IsAuthorizedMonster(new SqlConnectionStringBuilder(database.Database.GetConnectionString())))) return false;
        var actual = await database.Database.SqlQueryRaw<string>("SELECT DB_NAME() AS [Value]").SingleAsync(ct);
        return string.Equals(actual, expectedDatabase, StringComparison.Ordinal);
    }

    public async Task<bool> ClaimAsync(Guid instance, Guid actor, string expectedDatabase, CancellationToken ct)
    {
        await using var transaction = await database.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        await database.Database.ExecuteSqlRawAsync("""
            DECLARE @result int;
            EXEC @result=sys.sp_getapplock @Resource=N'SurenosTours.Operations',
                @LockMode='Exclusive', @LockOwner='Transaction', @LockTimeout=10000;
            IF @result < 0 THROW 51001, 'Demo preparation lock unavailable.', 1;
            """, ct);
        database.ChangeTracker.Clear();
        if (!await MatchesAsync(expectedDatabase, ct) || await database.AuditLogs.AnyAsync(x => x.EventType == "DemoSeedClaimed", ct)
            || await database.Customers.AnyAsync(ct) || await database.Drivers.AnyAsync(ct) || await database.Vehicles.AnyAsync(ct)
            || await database.TransportServices.AnyAsync(ct) || await database.ExpenseCategories.AnyAsync(ct)
            || await database.IncomeTransactions.AnyAsync(ct) || await database.ExpenseTransactions.AnyAsync(ct)
            || await database.AccountsPayable.AnyAsync(ct) || await database.AccountsReceivable.AnyAsync(ct)) return false;
        database.AuditLogs.Add(new AuditLog("DemoSeedClaimed", "DemoEnvironment", instance, "Carga sintética autorizada; no repetir sobre esta base.", actor));
        await database.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return true;
    }
}
