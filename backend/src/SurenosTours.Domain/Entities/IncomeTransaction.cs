using SurenosTours.Domain.Common;
using SurenosTours.Domain.Enums;

namespace SurenosTours.Domain.Entities;

public sealed class IncomeTransaction : FinancialRecord
{
    public Guid? AccountReceivableId { get; private set; }
    // Direct association only. Account-linked movements derive their service through the account.
    public Guid? TransportServiceId { get; private set; }
    public DateTimeOffset OccurredAt { get; private set; }
    public PaymentMethod PaymentMethod { get; private set; }
    public string Description { get; private set; } = null!;

    private IncomeTransaction() { }

    private IncomeTransaction(decimal amount, Currency currency, PaymentMethod paymentMethod,
        DateTimeOffset occurredAt, string description, Guid? actorId) : base(amount, currency, actorId)
    {
        PaymentMethod = Guard.Defined(paymentMethod);
        OccurredAt = occurredAt.ToUniversalTime();
        Description = Guard.Text(description, 500, nameof(description));
    }

    public static IncomeTransaction ForAccount(AccountReceivable account, decimal amount,
        PaymentMethod paymentMethod, DateTimeOffset occurredAt, string description, Guid? actorId = null)
    {
        ArgumentNullException.ThrowIfNull(account);
        if (account.IsVoided) throw new InvalidOperationException("A voided account cannot receive movements.");
        return new IncomeTransaction(amount, account.Currency, paymentMethod, occurredAt, description, actorId)
        {
            AccountReceivableId = account.Id
        };
    }

    public static IncomeTransaction Standalone(decimal amount, Currency currency, PaymentMethod paymentMethod,
        DateTimeOffset occurredAt, string description, Guid? transportServiceId = null, Guid? actorId = null) =>
        new(amount, currency, paymentMethod, occurredAt, description, actorId)
        {
            TransportServiceId = Guard.OptionalId(transportServiceId, nameof(transportServiceId))
        };

    public Guid? ResolveTransportServiceId(AccountReceivable? account = null)
    {
        if (AccountReceivableId is null) return TransportServiceId;
        if (account is null || account.Id != AccountReceivableId)
            throw new ArgumentException("Supply the account linked to this movement.", nameof(account));
        return account.TransportServiceId;
    }
}
