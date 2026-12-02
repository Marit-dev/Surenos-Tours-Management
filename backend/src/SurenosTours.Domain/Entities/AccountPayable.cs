using SurenosTours.Domain.Common;
using SurenosTours.Domain.Enums;

namespace SurenosTours.Domain.Entities;

public sealed class AccountPayable : FinancialRecord
{
    public string CreditorName { get; private set; } = null!;
    public string Description { get; private set; } = null!;
    public Guid? TransportServiceId { get; private set; }
    public DateOnly? DueDate { get; private set; }

    private AccountPayable() { }

    public AccountPayable(string creditorName, string description, decimal amount, Currency currency,
        DateOnly? dueDate = null, Guid? transportServiceId = null, Guid? actorId = null) : base(amount, currency, actorId)
    {
        CreditorName = Guard.Text(creditorName, 200, nameof(creditorName));
        Description = Guard.Text(description, 500, nameof(description));
        DueDate = dueDate;
        TransportServiceId = Guard.OptionalId(transportServiceId, nameof(transportServiceId));
    }

    public decimal CalculateOutstandingBalance(IEnumerable<ExpenseTransaction> transactions)
    {
        ArgumentNullException.ThrowIfNull(transactions);
        decimal paid = 0;
        var movementIds = new HashSet<Guid>();
        foreach (var transaction in transactions)
        {
            if (!movementIds.Add(transaction.Id))
                throw new ArgumentException("The account ledger contains duplicate movements.");
            if (transaction.AccountPayableId != Id || transaction.Currency != Currency)
                throw new ArgumentException("Every movement must belong to this account and currency.");
            if (!transaction.IsVoided) paid += transaction.Amount;
        }
        return Amount - paid;
    }
}
