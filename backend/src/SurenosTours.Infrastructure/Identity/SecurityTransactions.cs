using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using SurenosTours.Domain.Entities;
using SurenosTours.Infrastructure.Persistence;

namespace SurenosTours.Infrastructure.Identity;

internal sealed class SecurityTransactions(ApplicationDbContext database)
{
    // Every security mutation uses the same transaction-owned lock, across application instances.
    public async Task<IDbContextTransaction> BeginAsync(CancellationToken cancellationToken)
    {
        var transaction = await database.Database.BeginTransactionAsync(cancellationToken);
        try
        {
            await database.Database.ExecuteSqlRawAsync("""
                DECLARE @result int;
                EXEC @result = sys.sp_getapplock
                    @Resource = N'SurenosTours.Security.UserAdministration',
                    @LockMode = 'Exclusive', @LockOwner = 'Transaction', @LockTimeout = 10000;
                IF @result < 0 THROW 51001, 'Security operation lock unavailable.', 1;
                """, cancellationToken);
            // Refresh anything loaded by middleware before acquiring the security lock.
            database.ChangeTracker.Clear();
            return transaction;
        }
        catch
        {
            await transaction.DisposeAsync();
            throw;
        }
    }

    public async Task AuditAsync(string eventType, Guid targetUserId, Guid? actorId, CancellationToken cancellationToken)
    {
        database.AuditLogs.Add(new AuditLog(eventType, "ApplicationUser", targetUserId,
            "Operación de seguridad de usuario.", actorId));
        await database.SaveChangesAsync(cancellationToken);
    }
}
