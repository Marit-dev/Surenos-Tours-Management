using SurenosTours.Domain.Enums;

namespace SurenosTours.Domain.Common;

public abstract class FinancialRecord : AuditableEntity
{
    public decimal Amount { get; private set; }
    public Currency Currency { get; private set; }
    public byte[] RowVersion { get; private set; } = [];
    public bool IsVoided { get; private set; }
    public DateTimeOffset? VoidedAt { get; private set; }
    public Guid? VoidedByUserId { get; private set; }
    public string? VoidReason { get; private set; }

    protected FinancialRecord() { }
    protected FinancialRecord(decimal amount, Currency currency, Guid? actorId) : base(actorId)
    {
        Amount = Guard.Money(amount);
        Currency = Guard.Defined(currency);
    }

    // Account ledger writes touch existing audit metadata so SQL rowversion changes too.
    public void RecordLedgerChange(Guid actorId)
    {
        if (this is not (SurenosTours.Domain.Entities.AccountReceivable or SurenosTours.Domain.Entities.AccountPayable))
            throw new InvalidOperationException("Only accounts own a ledger.");
        if (IsVoided) throw new InvalidOperationException("A voided account cannot change its ledger.");
        MarkUpdated(Guard.Id(actorId, nameof(actorId)));
    }

    public void Void(string reason, Guid? actorId = null)
    {
        if (IsVoided) throw new InvalidOperationException("The record is already voided.");
        var validReason = Guard.Text(reason, 500, nameof(reason));
        var validActor = Guard.OptionalId(actorId, nameof(actorId));
        IsVoided = true;
        VoidReason = validReason;
        VoidedAt = DateTimeOffset.UtcNow;
        VoidedByUserId = validActor;
        MarkUpdated(validActor);
    }
}
