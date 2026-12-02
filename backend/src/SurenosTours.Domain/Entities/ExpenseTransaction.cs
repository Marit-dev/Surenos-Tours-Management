using SurenosTours.Domain.Common;
using SurenosTours.Domain.Enums;

namespace SurenosTours.Domain.Entities;

public sealed class ExpenseTransaction : FinancialRecord
{
    public Guid? AccountPayableId { get; private set; }
    // Direct association only. Account-linked movements derive their service through the account.
    public Guid? TransportServiceId { get; private set; }
    public Guid ExpenseCategoryId { get; private set; }
    public DateTimeOffset OccurredAt { get; private set; }
    public PaymentMethod PaymentMethod { get; private set; }
    public string Description { get; private set; } = null!;

    private ExpenseTransaction() { }

    private ExpenseTransaction(decimal amount, Currency currency, Guid expenseCategoryId, PaymentMethod paymentMethod,
        DateTimeOffset occurredAt, string description, Guid? actorId) : base(amount, currency, actorId)
    {
        ExpenseCategoryId = Guard.Id(expenseCategoryId, nameof(expenseCategoryId));
        PaymentMethod = Guard.Defined(paymentMethod);
        OccurredAt = occurredAt.ToUniversalTime();
        Description = Guard.Text(description, 500, nameof(description));
    }

    public static ExpenseTransaction ForAccount(AccountPayable account, decimal amount,
        Guid expenseCategoryId, PaymentMethod paymentMethod, DateTimeOffset occurredAt, string description, Guid? actorId = null)
    {
        ArgumentNullException.ThrowIfNull(account);
        if (account.IsVoided) throw new InvalidOperationException("A voided account cannot receive movements.");
        return new ExpenseTransaction(amount, account.Currency, expenseCategoryId, paymentMethod, occurredAt, description, actorId)
        {
            AccountPayableId = account.Id
        };
    }

    public static ExpenseTransaction Standalone(decimal amount, Currency currency, Guid expenseCategoryId, PaymentMethod paymentMethod,
        DateTimeOffset occurredAt, string description, Guid? transportServiceId = null, Guid? actorId = null) =>
        new(amount, currency, expenseCategoryId, paymentMethod, occurredAt, description, actorId)
        {
            TransportServiceId = Guard.OptionalId(transportServiceId, nameof(transportServiceId))
        };

    public Guid? ResolveTransportServiceId(AccountPayable? account = null)
    {
        if (AccountPayableId is null) return TransportServiceId;
        if (account is null || account.Id != AccountPayableId)
            throw new ArgumentException("Supply the account linked to this movement.", nameof(account));
        return account.TransportServiceId;
    }
}
