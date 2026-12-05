using System.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace SurenosTours.Infrastructure.Persistence;

internal static class OperationalTransactions
{
    // One database-scoped transaction-owned lock, shared by ALL operational/catalog/financial mutations.
    public static async Task<IDbContextTransaction> BeginAsync(ApplicationDbContext database, CancellationToken ct)
    {
        var transaction = await database.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        try
        {
            await database.Database.ExecuteSqlRawAsync("""
                DECLARE @result int;
                EXEC @result = sys.sp_getapplock @Resource=N'SurenosTours.Operations',
                    @LockMode='Exclusive', @LockOwner='Transaction', @LockTimeout=10000;
                IF @result < 0 THROW 51002, 'Operational lock unavailable.', 1;
                """, ct);
            database.ChangeTracker.Clear();
            return transaction;
        }
        catch { await transaction.DisposeAsync(); throw; }
    }
}
