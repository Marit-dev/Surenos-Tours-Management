using Microsoft.EntityFrameworkCore;
using SurenosTours.Application.Finance;
using SurenosTours.Domain.Enums;

namespace SurenosTours.Infrastructure.Finance;

internal sealed partial class FinancialRepository
{
    private sealed class MovementRow
    {
        public Guid Id { get; init; }
        public decimal Amount { get; init; }
        public Currency Currency { get; init; }
        public PaymentMethod PaymentMethod { get; init; }
        public DateTimeOffset OccurredAt { get; init; }
        public string Description { get; init; } = null!;
        public Guid? DirectServiceId { get; init; }
        public Guid? AccountId { get; init; }
        public Guid? ResolvedServiceId { get; init; }
        public string? ServiceCode { get; init; }
        public Guid? CategoryId { get; init; }
        public string? CategoryName { get; init; }
        public bool IsVoided { get; init; }
        public string? VoidReason { get; init; }
        public DateTimeOffset? VoidedAt { get; init; }
        public Guid? VoidedByUserId { get; init; }
        public byte[] Version { get; init; } = [];
        public DateTimeOffset CreatedAt { get; init; }
    }
    private IQueryable<MovementRow> MovementRows(bool income) => income
        ? from m in database.IncomeTransactions.AsNoTracking()
          join a in database.AccountsReceivable on m.AccountReceivableId equals a.Id into accounts
          from a in accounts.DefaultIfEmpty()
          join s in database.TransportServices on (m.TransportServiceId ?? (Guid?)a.TransportServiceId) equals s.Id into services
          from s in services.DefaultIfEmpty()
          select new MovementRow { Id = m.Id, Amount = m.Amount, Currency = m.Currency, PaymentMethod = m.PaymentMethod, OccurredAt = m.OccurredAt,
              Description = m.Description, DirectServiceId = m.TransportServiceId, AccountId = m.AccountReceivableId,
              ResolvedServiceId = m.TransportServiceId ?? (Guid?)a.TransportServiceId, ServiceCode = s.Code, CategoryId = null, CategoryName = null,
              IsVoided = m.IsVoided, VoidReason = m.VoidReason, VoidedAt = m.VoidedAt, VoidedByUserId = m.VoidedByUserId, Version = m.RowVersion, CreatedAt = m.CreatedAt }
        : from m in database.ExpenseTransactions.AsNoTracking()
          join a in database.AccountsPayable on m.AccountPayableId equals a.Id into accounts
          from a in accounts.DefaultIfEmpty()
          join s in database.TransportServices on (m.TransportServiceId ?? a.TransportServiceId) equals s.Id into services
          from s in services.DefaultIfEmpty()
          join c in database.ExpenseCategories on m.ExpenseCategoryId equals c.Id
          select new MovementRow { Id = m.Id, Amount = m.Amount, Currency = m.Currency, PaymentMethod = m.PaymentMethod, OccurredAt = m.OccurredAt,
              Description = m.Description, DirectServiceId = m.TransportServiceId, AccountId = m.AccountPayableId,
              ResolvedServiceId = m.TransportServiceId ?? a.TransportServiceId, ServiceCode = s.Code, CategoryId = c.Id, CategoryName = c.Name,
              IsVoided = m.IsVoided, VoidReason = m.VoidReason, VoidedAt = m.VoidedAt, VoidedByUserId = m.VoidedByUserId, Version = m.RowVersion, CreatedAt = m.CreatedAt };
    private static MovementResponse Describe(MovementRow x) => new(x.Id, x.Amount, x.Currency, x.PaymentMethod, x.OccurredAt, x.Description,
        x.DirectServiceId, x.AccountId, x.ResolvedServiceId, x.ServiceCode, x.CategoryId, x.CategoryName, x.IsVoided, x.VoidReason, x.VoidedAt, x.VoidedByUserId, Convert.ToBase64String(x.Version));
    public async Task<MovementResponse?> MovementAsync(bool income, Guid id, CancellationToken ct) => await MovementRows(income).SingleOrDefaultAsync(x => x.Id == id, ct) is { } row ? Describe(row) : null;
    public async Task<FinancialPage<MovementResponse>> MovementsAsync(bool income, MovementQuery q, DateTimeOffset? from, DateTimeOffset? to, CancellationToken ct)
    {
        var found = MovementRows(income);
        if (!string.IsNullOrEmpty(q.Search)) found = found.Where(x => x.Description.Contains(q.Search) || x.ServiceCode != null && x.ServiceCode.Contains(q.Search));
        if (from.HasValue) found = found.Where(x => x.OccurredAt >= from.Value);
        if (to.HasValue) found = found.Where(x => x.OccurredAt < to.Value);
        if (q.Currency.HasValue) found = found.Where(x => x.Currency == q.Currency.Value);
        if (q.PaymentMethod.HasValue) found = found.Where(x => x.PaymentMethod == q.PaymentMethod.Value);
        if (q.ServiceId.HasValue) found = found.Where(x => x.ResolvedServiceId == q.ServiceId.Value);
        if (q.IsVoided.HasValue) found = found.Where(x => x.IsVoided == q.IsVoided.Value);
        if (q.CategoryId.HasValue) found = found.Where(x => x.CategoryId == q.CategoryId.Value);
        if (q.AccountId.HasValue) found = found.Where(x => x.AccountId == q.AccountId.Value);
        var count = await found.CountAsync(ct);
        var rows = await found.OrderByDescending(x => x.OccurredAt).ThenByDescending(x => x.CreatedAt).ThenBy(x => x.Id).Skip((q.Page - 1) * q.PageSize).Take(q.PageSize).ToListAsync(ct);
        return new(rows.Select(Describe).ToArray(), q.Page, q.PageSize, count);
    }
    private sealed class AccountRow
    {
        public Guid Id { get; init; }
        public string Counterparty { get; init; } = null!;
        public string Description { get; init; } = null!;
        public Guid? ServiceId { get; init; }
        public string? ServiceCode { get; init; }
        public decimal Amount { get; init; }
        public Currency Currency { get; init; }
        public decimal Paid { get; init; }
        public DateOnly? DueDate { get; init; }
        public bool IsVoided { get; init; }
        public string? VoidReason { get; init; }
        public DateTimeOffset? VoidedAt { get; init; }
        public Guid? VoidedByUserId { get; init; }
        public byte[] Version { get; init; } = [];
        public DateTimeOffset CreatedAt { get; init; }
    }
    private IQueryable<AccountRow> AccountRows(bool receivable) => receivable
        ? from a in database.AccountsReceivable.AsNoTracking()
          join s in database.TransportServices on a.TransportServiceId equals s.Id
          join c in database.Customers on s.CustomerId equals c.Id
          select new AccountRow { Id = a.Id, Counterparty = c.FirstName + " " + c.LastName, Description = s.Code, ServiceId = s.Id, ServiceCode = s.Code, Amount = a.Amount, Currency = a.Currency,
              Paid = database.IncomeTransactions.Where(m => m.AccountReceivableId == a.Id && !m.IsVoided).Sum(m => (decimal?)m.Amount) ?? 0,
              DueDate = a.DueDate, IsVoided = a.IsVoided, VoidReason = a.VoidReason, VoidedAt = a.VoidedAt, VoidedByUserId = a.VoidedByUserId, Version = a.RowVersion, CreatedAt = a.CreatedAt }
        : from a in database.AccountsPayable.AsNoTracking()
          join s in database.TransportServices on a.TransportServiceId equals s.Id into services
          from s in services.DefaultIfEmpty()
          select new AccountRow { Id = a.Id, Counterparty = a.CreditorName, Description = a.Description, ServiceId = a.TransportServiceId, ServiceCode = s.Code, Amount = a.Amount, Currency = a.Currency,
              Paid = database.ExpenseTransactions.Where(m => m.AccountPayableId == a.Id && !m.IsVoided).Sum(m => (decimal?)m.Amount) ?? 0,
              DueDate = a.DueDate, IsVoided = a.IsVoided, VoidReason = a.VoidReason, VoidedAt = a.VoidedAt, VoidedByUserId = a.VoidedByUserId, Version = a.RowVersion, CreatedAt = a.CreatedAt };
    private static AccountResponse Describe(AccountRow x, DateOnly today) => new(x.Id, x.Counterparty, x.Description, x.ServiceId, x.ServiceCode,
        x.Amount, x.Currency, x.Paid, x.Amount - x.Paid, FinancialManagement.Status(x.IsVoided, x.Amount, x.Paid), x.DueDate,
        !x.IsVoided && x.Amount > x.Paid && x.DueDate < today, x.IsVoided, x.VoidReason, x.VoidedAt, x.VoidedByUserId, Convert.ToBase64String(x.Version));
    public async Task<AccountResponse?> AccountAsync(bool receivable, Guid id, DateOnly today, CancellationToken ct) => await AccountRows(receivable).SingleOrDefaultAsync(x => x.Id == id, ct) is { } row ? Describe(row, today) : null;
    public async Task<FinancialPage<AccountResponse>> AccountsAsync(bool receivable, AccountQuery q, DateOnly today, CancellationToken ct)
    {
        var found = AccountRows(receivable);
        if (!string.IsNullOrEmpty(q.Search)) found = found.Where(x => x.Counterparty.Contains(q.Search) || x.Description.Contains(q.Search) || x.ServiceCode != null && x.ServiceCode.Contains(q.Search));
        if (q.Currency.HasValue) found = found.Where(x => x.Currency == q.Currency.Value);
        if (q.ServiceId.HasValue) found = found.Where(x => x.ServiceId == q.ServiceId.Value);
        if (q.DueFrom.HasValue) found = found.Where(x => x.DueDate >= q.DueFrom.Value);
        if (q.DueTo.HasValue) found = found.Where(x => x.DueDate <= q.DueTo.Value);
        if (q.Overdue.HasValue) found = found.Where(x => (!x.IsVoided && x.Amount > x.Paid && x.DueDate < today) == q.Overdue.Value);
        found = q.Status switch
        {
            FinancialStatus.Voided => found.Where(x => x.IsVoided), FinancialStatus.Pending => found.Where(x => !x.IsVoided && x.Paid == 0),
            FinancialStatus.PartiallyPaid => found.Where(x => !x.IsVoided && x.Paid > 0 && x.Paid < x.Amount), FinancialStatus.Paid => found.Where(x => !x.IsVoided && x.Paid >= x.Amount), _ => found
        };
        var count = await found.CountAsync(ct);
        var rows = await found.OrderByDescending(x => x.CreatedAt).ThenBy(x => x.Id).Skip((q.Page - 1) * q.PageSize).Take(q.PageSize).ToListAsync(ct);
        return new(rows.Select(x => Describe(x, today)).ToArray(), q.Page, q.PageSize, count);
    }
}
