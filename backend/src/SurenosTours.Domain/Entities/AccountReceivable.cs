using SurenosTours.Domain.Common;

namespace SurenosTours.Domain.Entities;

public sealed class AccountReceivable : FinancialRecord
{
    public Guid TransportServiceId { get; private set; }
    public DateOnly? DueDate { get; private set; }

    private AccountReceivable() { }

    public AccountReceivable(TransportService service, DateOnly? dueDate = null, Guid? actorId = null)
        : base((service ?? throw new ArgumentNullException(nameof(service))).AgreedAmount, service.Currency, actorId)
    {
        TransportServiceId = service.Id;
        DueDate = dueDate;
    }

    // Caller must supply the complete account ledger, never a filtered or paginated subset.
    public decimal CalculateOutstandingBalance(IEnumerable<IncomeTransaction> transactions)
    {
        ArgumentNullException.ThrowIfNull(transactions);
        decimal paid = 0;
        var movementIds = new HashSet<Guid>();
        foreach (var transaction in transactions)
        {
            if (!movementIds.Add(transaction.Id))
                throw new ArgumentException("The account ledger contains duplicate movements.");
            if (transaction.AccountReceivableId != Id || transaction.Currency != Currency)
                throw new ArgumentException("Every movement must belong to this account and currency.");
            if (!transaction.IsVoided) paid += transaction.Amount;
        }
        return Amount - paid;
    }
}
