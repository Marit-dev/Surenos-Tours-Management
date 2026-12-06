using Microsoft.EntityFrameworkCore;
using SurenosTours.Application.Finance;
using SurenosTours.Application.Reporting;
using SurenosTours.Domain.Enums;
using SurenosTours.Infrastructure.Persistence;

namespace SurenosTours.Infrastructure.Reporting;

// Read-only aggregates executed in SQL Server. No entity is tracked, modified or returned.
internal sealed class ReportingRepository(ApplicationDbContext database) : IReportingRepository
{
    private const int ActivityLimit = 6;
    private const int MovementLimit = 8;
    private static readonly Currency[] AllCurrencies = [Currency.DOP, Currency.USD];

    private sealed class ServiceRow
    {
        public Guid Id { get; init; }
        public string Code { get; init; } = null!;
        public Guid CustomerId { get; init; }
        public string CustomerName { get; init; } = null!;
        public TripType TripType { get; init; }
        public ServiceStatus Status { get; init; }
        public DateTimeOffset ScheduledAt { get; init; }
        public decimal AgreedAmount { get; init; }
        public Currency Currency { get; init; }
        public DateTimeOffset CreatedAt { get; init; }
    }

    // Every service owns exactly one outbound leg (unique TransportServiceId + LegType). Joining on it counts a
    // round trip once and yields the scheduled date. Retired return drafts never participate.
    private IQueryable<ServiceRow> ServiceRows() =>
        from s in database.TransportServices.AsNoTracking()
        join l in database.ServiceLegs.AsNoTracking() on s.Id equals l.TransportServiceId
        join c in database.Customers.AsNoTracking() on s.CustomerId equals c.Id
        where l.LegType == LegType.Outbound
        select new ServiceRow
        {
            Id = s.Id, Code = s.Code, CustomerId = c.Id, CustomerName = c.FirstName + " " + c.LastName, TripType = s.TripType,
            Status = s.Status, ScheduledAt = l.DepartureAt, AgreedAmount = s.AgreedAmount, Currency = s.Currency, CreatedAt = s.CreatedAt
        };

    public async Task<DashboardResponse> DashboardAsync(ReportPeriod p, ReportGranularity granularity, Currency? currency, DateOnly today, DateTimeOffset now, CancellationToken ct)
    {
        var currencies = currency is { } only ? new[] { only } : AllCurrencies;

        // Operations: period counts use the scheduled outbound departure; current counts use every service.
        var periodByStatus = await (from s in database.TransportServices.AsNoTracking()
                                    join l in database.ServiceLegs.AsNoTracking() on s.Id equals l.TransportServiceId
                                    where l.LegType == LegType.Outbound && l.DepartureAt >= p.Start && l.DepartureAt < p.End
                                    group s by s.Status into g
                                    select new { Status = g.Key, Count = g.Count() }).ToListAsync(ct);
        var currentByStatus = await database.TransportServices.AsNoTracking().GroupBy(s => s.Status)
            .Select(g => new { Status = g.Key, Count = g.Count() }).ToListAsync(ct);
        var customers = await database.Customers.AsNoTracking().CountAsync(x => x.IsActive, ct);
        var drivers = await database.Drivers.AsNoTracking().CountAsync(x => x.IsActive, ct);
        var vehicles = await database.Vehicles.AsNoTracking().CountAsync(x => x.IsActive, ct);
        var upcoming = UpcomingLegs(now);
        var upcomingCount = await upcoming.CountAsync(ct);
        var upcomingItems = await upcoming.OrderBy(x => x.DepartureAt).ThenBy(x => x.ServiceCode).Take(ActivityLimit).ToListAsync(ct);

        static IReadOnlyList<StatusCount> Statuses(IEnumerable<(ServiceStatus Status, int Count)> rows) =>
            Enum.GetValues<ServiceStatus>().Select(status => new StatusCount(status, rows.Where(x => x.Status == status).Sum(x => x.Count))).ToArray();
        var operations = new OperationalSummary(periodByStatus.Sum(x => x.Count), Statuses(periodByStatus.Select(x => (x.Status, x.Count))),
            Statuses(currentByStatus.Select(x => (x.Status, x.Count))), customers, drivers, vehicles, upcomingCount);

        // Cash flow of the period: only movements in force, a collection or payment is a single movement.
        var incomes = await database.IncomeTransactions.AsNoTracking()
            .Where(m => !m.IsVoided && m.OccurredAt >= p.Start && m.OccurredAt < p.End && (currency == null || m.Currency == currency))
            .GroupBy(m => m.Currency).Select(g => new { Currency = g.Key, Total = g.Sum(m => m.Amount) }).ToListAsync(ct);
        var expenses = await database.ExpenseTransactions.AsNoTracking()
            .Where(m => !m.IsVoided && m.OccurredAt >= p.Start && m.OccurredAt < p.End && (currency == null || m.Currency == currency))
            .GroupBy(m => m.Currency).Select(g => new { Currency = g.Key, Total = g.Sum(m => m.Amount) }).ToListAsync(ct);

        // Current obligations, regardless of the selected period. Voided accounts and voided movements are excluded.
        var receivables = await database.AccountsReceivable.AsNoTracking().Where(a => !a.IsVoided && (currency == null || a.Currency == currency))
            .GroupBy(a => a.Currency).Select(g => new { Currency = g.Key, Original = g.Sum(a => a.Amount), Overdue = g.Sum(a => a.DueDate < today ? a.Amount : 0m) }).ToListAsync(ct);
        var collected = await (from m in database.IncomeTransactions.AsNoTracking()
                               join a in database.AccountsReceivable.AsNoTracking() on m.AccountReceivableId equals a.Id
                               where !m.IsVoided && !a.IsVoided && (currency == null || a.Currency == currency)
                               group new { m.Amount, a.DueDate } by a.Currency into g
                               select new { Currency = g.Key, Paid = g.Sum(x => x.Amount), OverduePaid = g.Sum(x => x.DueDate < today ? x.Amount : 0m) }).ToListAsync(ct);
        var overdueReceivables = await database.AccountsReceivable.AsNoTracking()
            .Where(a => !a.IsVoided && (currency == null || a.Currency == currency) && a.DueDate < today
                && a.Amount > (database.IncomeTransactions.Where(m => m.AccountReceivableId == a.Id && !m.IsVoided).Sum(m => (decimal?)m.Amount) ?? 0m))
            .GroupBy(a => a.Currency).Select(g => new { Currency = g.Key, Count = g.Count() }).ToListAsync(ct);
        var payables = await database.AccountsPayable.AsNoTracking().Where(a => !a.IsVoided && (currency == null || a.Currency == currency))
            .GroupBy(a => a.Currency).Select(g => new { Currency = g.Key, Original = g.Sum(a => a.Amount), Overdue = g.Sum(a => a.DueDate < today ? a.Amount : 0m) }).ToListAsync(ct);
        var paid = await (from m in database.ExpenseTransactions.AsNoTracking()
                          join a in database.AccountsPayable.AsNoTracking() on m.AccountPayableId equals a.Id
                          where !m.IsVoided && !a.IsVoided && (currency == null || a.Currency == currency)
                          group new { m.Amount, a.DueDate } by a.Currency into g
                          select new { Currency = g.Key, Paid = g.Sum(x => x.Amount), OverduePaid = g.Sum(x => x.DueDate < today ? x.Amount : 0m) }).ToListAsync(ct);
        var overduePayables = await database.AccountsPayable.AsNoTracking()
            .Where(a => !a.IsVoided && (currency == null || a.Currency == currency) && a.DueDate < today
                && a.Amount > (database.ExpenseTransactions.Where(m => m.AccountPayableId == a.Id && !m.IsVoided).Sum(m => (decimal?)m.Amount) ?? 0m))
            .GroupBy(a => a.Currency).Select(g => new { Currency = g.Key, Count = g.Count() }).ToListAsync(ct);

        var finance = currencies.Select(c =>
        {
            decimal income = incomes.Where(x => x.Currency == c).Sum(x => x.Total), expense = expenses.Where(x => x.Currency == c).Sum(x => x.Total);
            var ar = receivables.SingleOrDefault(x => x.Currency == c); var arPaid = collected.SingleOrDefault(x => x.Currency == c);
            var ap = payables.SingleOrDefault(x => x.Currency == c); var apPaid = paid.SingleOrDefault(x => x.Currency == c);
            return new CurrencySummary(c, income, expense, income - expense,
                (ar?.Original ?? 0) - (arPaid?.Paid ?? 0), (ar?.Overdue ?? 0) - (arPaid?.OverduePaid ?? 0), overdueReceivables.Where(x => x.Currency == c).Sum(x => x.Count),
                (ap?.Original ?? 0) - (apPaid?.Paid ?? 0), (ap?.Overdue ?? 0) - (apPaid?.OverduePaid ?? 0), overduePayables.Where(x => x.Currency == c).Sum(x => x.Count));
        }).ToArray();

        // Series: SQL groups by Dominican calendar day; monthly buckets are rolled up from those daily sums.
        var offset = ReportingQueries.ZoneOffsetHours;
        var dailyIncome = await database.IncomeTransactions.AsNoTracking()
            .Where(m => !m.IsVoided && m.OccurredAt >= p.Start && m.OccurredAt < p.End && (currency == null || m.Currency == currency))
            .Select(m => new { Local = m.OccurredAt.AddHours(offset), m.Currency, m.Amount })
            .GroupBy(x => new { x.Local.Year, x.Local.Month, x.Local.Day, x.Currency })
            .Select(g => new { g.Key.Year, g.Key.Month, g.Key.Day, g.Key.Currency, Total = g.Sum(x => x.Amount) }).ToListAsync(ct);
        var dailyExpense = await database.ExpenseTransactions.AsNoTracking()
            .Where(m => !m.IsVoided && m.OccurredAt >= p.Start && m.OccurredAt < p.End && (currency == null || m.Currency == currency))
            .Select(m => new { Local = m.OccurredAt.AddHours(offset), m.Currency, m.Amount })
            .GroupBy(x => new { x.Local.Year, x.Local.Month, x.Local.Day, x.Currency })
            .Select(g => new { g.Key.Year, g.Key.Month, g.Key.Day, g.Key.Currency, Total = g.Sum(x => x.Amount) }).ToListAsync(ct);
        DateOnly Bucket(int year, int month, int day) => granularity == ReportGranularity.Day ? new DateOnly(year, month, day) : new DateOnly(year, month, 1);
        var buckets = new List<DateOnly>();
        for (var day = granularity == ReportGranularity.Day ? p.From : new DateOnly(p.From.Year, p.From.Month, 1); day <= p.To;
             day = granularity == ReportGranularity.Day ? day.AddDays(1) : day.AddMonths(1)) buckets.Add(day);
        var cashFlow = currencies.Select(c => new CashFlowSeries(c, buckets.Select(b => new CashFlowPoint(b,
            dailyIncome.Where(x => x.Currency == c && Bucket(x.Year, x.Month, x.Day) == b).Sum(x => x.Total),
            dailyExpense.Where(x => x.Currency == c && Bucket(x.Year, x.Month, x.Day) == b).Sum(x => x.Total))).ToArray())).ToArray();

        var byCategory = await (from m in database.ExpenseTransactions.AsNoTracking()
                                join c in database.ExpenseCategories.AsNoTracking() on m.ExpenseCategoryId equals c.Id
                                where !m.IsVoided && m.OccurredAt >= p.Start && m.OccurredAt < p.End && (currency == null || m.Currency == currency)
                                group m.Amount by new { c.Id, c.Name, m.Currency } into g
                                select new { g.Key.Id, g.Key.Name, g.Key.Currency, Total = g.Sum() }).ToListAsync(ct);
        var categories = byCategory.OrderBy(x => x.Currency).ThenByDescending(x => x.Total).ThenBy(x => x.Name)
            .Select(x => new CategoryTotal(x.Id, x.Name, x.Currency, x.Total)).ToArray();

        var recentServices = await ServiceRows().OrderByDescending(x => x.CreatedAt).ThenBy(x => x.Id).Take(ActivityLimit)
            .Select(x => new { x.Id, x.Code, x.CustomerName, x.TripType, x.Status, x.ScheduledAt, x.AgreedAmount, x.Currency }).ToListAsync(ct);
        // Most recent movements in force, limited per currency so each currency view has its own activity.
        var movements = new List<RecentMovementItem>();
        foreach (var c in currencies)
        {
            var latest = (await Movements().Where(x => x.Currency == c).OrderByDescending(x => x.OccurredAt).ThenByDescending(x => x.CreatedAt).Take(MovementLimit).ToListAsync(ct))
                .Concat(await Movements(false).Where(x => x.Currency == c).OrderByDescending(x => x.OccurredAt).ThenByDescending(x => x.CreatedAt).Take(MovementLimit).ToListAsync(ct))
                .OrderByDescending(x => x.OccurredAt).ThenByDescending(x => x.CreatedAt).Take(MovementLimit);
            movements.AddRange(latest.Select(x => new RecentMovementItem(x.Id, x.Type, x.Amount, x.Currency, x.OccurredAt, x.Description, x.ServiceId, x.ServiceCode, x.CategoryName, x.AccountId)));
        }

        return new DashboardResponse(p.From, p.To, today, granularity, now, operations, finance, cashFlow, categories,
            upcomingItems.Select(x => new UpcomingLegItem(x.ServiceId, x.ServiceCode, x.LegType, x.Origin, x.Destination, x.DepartureAt, x.Status)).ToArray(),
            recentServices.Select(x => new RecentServiceItem(x.Id, x.Code, x.CustomerName, x.TripType, x.Status, x.ScheduledAt, x.AgreedAmount, x.Currency)).ToArray(),
            movements);
    }

    private sealed class LegRow
    {
        public Guid ServiceId { get; init; }
        public string ServiceCode { get; init; } = null!;
        public LegType LegType { get; init; }
        public string Origin { get; init; } = null!;
        public string Destination { get; init; } = null!;
        public DateTimeOffset DepartureAt { get; init; }
        public ServiceLegStatus Status { get; init; }
    }

    // Upcoming legs belong to the current itinerary of a non-cancelled service: a OneWay service keeps any retired
    // Return draft only as cancelled history, so it is excluded both by itinerary and by status.
    private IQueryable<LegRow> UpcomingLegs(DateTimeOffset now) =>
        from l in database.ServiceLegs.AsNoTracking()
        join s in database.TransportServices.AsNoTracking() on l.TransportServiceId equals s.Id
        where s.Status != ServiceStatus.Cancelled && (s.TripType == TripType.RoundTrip || l.LegType == LegType.Outbound)
            && (l.Status == ServiceLegStatus.Pending || l.Status == ServiceLegStatus.Confirmed) && l.DepartureAt >= now
        select new LegRow { ServiceId = s.Id, ServiceCode = s.Code, LegType = l.LegType, Origin = l.Origin, Destination = l.Destination, DepartureAt = l.DepartureAt, Status = l.Status };

    private sealed class MovementRow
    {
        public Guid Id { get; init; }
        public MovementType Type { get; init; }
        public decimal Amount { get; init; }
        public Currency Currency { get; init; }
        public PaymentMethod PaymentMethod { get; init; }
        public DateTimeOffset OccurredAt { get; init; }
        public string Description { get; init; } = null!;
        public Guid? ServiceId { get; init; }
        public string? ServiceCode { get; init; }
        public string? CategoryName { get; init; }
        public Guid? AccountId { get; init; }
        public DateTimeOffset CreatedAt { get; init; }
    }

    // Movements in force. Account-linked movements resolve their service through the account, never twice.
    private IQueryable<MovementRow> Movements(bool income = true) => income
        ? from m in database.IncomeTransactions.AsNoTracking()
          join a in database.AccountsReceivable.AsNoTracking() on m.AccountReceivableId equals a.Id into accounts
          from a in accounts.DefaultIfEmpty()
          join s in database.TransportServices.AsNoTracking() on (m.TransportServiceId ?? (Guid?)a.TransportServiceId) equals s.Id into services
          from s in services.DefaultIfEmpty()
          where !m.IsVoided
          select new MovementRow
          {
              Id = m.Id, Type = MovementType.Income, Amount = m.Amount, Currency = m.Currency, PaymentMethod = m.PaymentMethod, OccurredAt = m.OccurredAt,
              Description = m.Description, ServiceId = m.TransportServiceId ?? (Guid?)a.TransportServiceId, ServiceCode = s.Code, CategoryName = null,
              AccountId = m.AccountReceivableId, CreatedAt = m.CreatedAt
          }
        : from m in database.ExpenseTransactions.AsNoTracking()
          join a in database.AccountsPayable.AsNoTracking() on m.AccountPayableId equals a.Id into accounts
          from a in accounts.DefaultIfEmpty()
          join s in database.TransportServices.AsNoTracking() on (m.TransportServiceId ?? a.TransportServiceId) equals s.Id into services
          from s in services.DefaultIfEmpty()
          join c in database.ExpenseCategories.AsNoTracking() on m.ExpenseCategoryId equals c.Id
          where !m.IsVoided
          select new MovementRow
          {
              Id = m.Id, Type = MovementType.Expense, Amount = m.Amount, Currency = m.Currency, PaymentMethod = m.PaymentMethod, OccurredAt = m.OccurredAt,
              Description = m.Description, ServiceId = m.TransportServiceId ?? a.TransportServiceId, ServiceCode = s.Code, CategoryName = c.Name,
              AccountId = m.AccountPayableId, CreatedAt = m.CreatedAt
          };

    public async Task<ServiceReport> ServicesAsync(ServiceReportQuery q, ReportPeriod? p, CancellationToken ct)
    {
        var found = ServiceRows();
        if (p is not null) found = found.Where(x => x.ScheduledAt >= p.Start && x.ScheduledAt < p.End);
        if (q.Search is { } search) found = found.Where(x => x.Code.Contains(search) || x.CustomerName.Contains(search));
        if (q.Status.HasValue) found = found.Where(x => x.Status == q.Status.Value);
        if (q.CustomerId.HasValue) found = found.Where(x => x.CustomerId == q.CustomerId.Value);
        if (q.Currency.HasValue) found = found.Where(x => x.Currency == q.Currency.Value);
        var count = await found.CountAsync(ct);
        var totals = await found.GroupBy(x => x.Currency).Select(g => new
        {
            Currency = g.Key, Count = g.Count(),
            Cancelled = g.Sum(x => x.Status == ServiceStatus.Cancelled ? 1 : 0),
            Amount = g.Sum(x => x.Status == ServiceStatus.Cancelled ? 0m : x.AgreedAmount)
        }).ToListAsync(ct);
        var rows = await found.OrderByDescending(x => x.ScheduledAt).ThenBy(x => x.Code).Skip((q.Page - 1) * q.PageSize).Take(q.PageSize).ToListAsync(ct);
        return new(rows.Select(x => new ServiceReportItem(x.Id, x.Code, x.CustomerId, x.CustomerName, x.TripType, x.ScheduledAt, x.Status, x.AgreedAmount, x.Currency)).ToArray(),
            q.Page, q.PageSize, count, totals.OrderBy(x => x.Currency).Select(x => new ServiceReportTotal(x.Currency, x.Count, x.Cancelled, x.Amount)).ToArray());
    }

    public async Task<CashFlowReport> CashFlowAsync(CashFlowReportQuery q, Currency currency, ReportPeriod p, CancellationToken ct)
    {
        IQueryable<MovementRow> Filter(IQueryable<MovementRow> rows)
        {
            rows = rows.Where(x => x.Currency == currency && x.OccurredAt >= p.Start && x.OccurredAt < p.End);
            if (q.Search is { } search) rows = rows.Where(x => x.Description.Contains(search) || x.ServiceCode != null && x.ServiceCode.Contains(search)
                || x.CategoryName != null && x.CategoryName.Contains(search));
            return rows;
        }
        var incomes = Filter(Movements());
        var expenses = Filter(Movements(false));
        bool withIncome = q.Type is null or MovementType.Income, withExpense = q.Type is null or MovementType.Expense;
        // Totals cover the whole filtered set, never the visible page.
        var income = withIncome ? await incomes.SumAsync(x => (decimal?)x.Amount, ct) ?? 0 : 0;
        var expense = withExpense ? await expenses.SumAsync(x => (decimal?)x.Amount, ct) ?? 0 : 0;
        var incomeCount = withIncome ? await incomes.CountAsync(ct) : 0;
        var expenseCount = withExpense ? await expenses.CountAsync(ct) : 0;
        // Each source is ordered and limited in SQL; the combined page is merged from both windows.
        var window = q.Page * q.PageSize;
        var detail = new List<MovementRow>();
        if (withIncome) detail.AddRange(await Ordered(incomes).Take(window).ToListAsync(ct));
        if (withExpense) detail.AddRange(await Ordered(expenses).Take(window).ToListAsync(ct));
        var rows = detail.OrderByDescending(x => x.OccurredAt).ThenByDescending(x => x.CreatedAt).ThenBy(x => x.Id)
            .Skip((q.Page - 1) * q.PageSize).Take(q.PageSize).ToList();
        static IQueryable<MovementRow> Ordered(IQueryable<MovementRow> source) => source.OrderByDescending(x => x.OccurredAt).ThenByDescending(x => x.CreatedAt).ThenBy(x => x.Id);
        return new(p.From, p.To, currency, income, expense, income - expense, incomeCount, expenseCount,
            rows.Select(x => new CashFlowReportItem(x.Id, x.Type, x.Amount, x.PaymentMethod, x.OccurredAt, x.Description, x.ServiceId, x.ServiceCode, x.CategoryName, x.AccountId)).ToArray(),
            q.Page, q.PageSize, incomeCount + expenseCount);
    }

    private sealed class AccountRow
    {
        public Guid Id { get; init; }
        public string Counterparty { get; init; } = null!;
        public string Concept { get; init; } = null!;
        public Guid? ServiceId { get; init; }
        public string? ServiceCode { get; init; }
        public decimal Amount { get; init; }
        public decimal Paid { get; init; }
        public DateOnly? DueDate { get; init; }
        public bool IsVoided { get; init; }
        public Currency Currency { get; init; }
        public DateTimeOffset CreatedAt { get; init; }
    }

    // Paid amounts come from a grouped derived table joined once per account, so totals can be summed in SQL.
    private IQueryable<AccountRow> AccountRows(bool receivable)
    {
        if (receivable)
        {
            var collected = from m in database.IncomeTransactions.AsNoTracking()
                            where !m.IsVoided && m.AccountReceivableId != null
                            group m.Amount by m.AccountReceivableId into g
                            select new { AccountId = g.Key, Paid = g.Sum() };
            return from a in database.AccountsReceivable.AsNoTracking()
                   join s in database.TransportServices.AsNoTracking() on a.TransportServiceId equals s.Id
                   join c in database.Customers.AsNoTracking() on s.CustomerId equals c.Id
                   join x in collected on (Guid?)a.Id equals x.AccountId into payments
                   from x in payments.DefaultIfEmpty()
                   select new AccountRow
                   {
                       Id = a.Id, Counterparty = c.FirstName + " " + c.LastName, Concept = "Servicio " + s.Code, ServiceId = s.Id, ServiceCode = s.Code,
                       Amount = a.Amount, Paid = (decimal?)x.Paid ?? 0m, DueDate = a.DueDate, IsVoided = a.IsVoided, Currency = a.Currency, CreatedAt = a.CreatedAt
                   };
        }
        var settled = from m in database.ExpenseTransactions.AsNoTracking()
                      where !m.IsVoided && m.AccountPayableId != null
                      group m.Amount by m.AccountPayableId into g
                      select new { AccountId = g.Key, Paid = g.Sum() };
        return from a in database.AccountsPayable.AsNoTracking()
               join s in database.TransportServices.AsNoTracking() on a.TransportServiceId equals s.Id into services
               from s in services.DefaultIfEmpty()
               join x in settled on (Guid?)a.Id equals x.AccountId into payments
               from x in payments.DefaultIfEmpty()
               select new AccountRow
               {
                   Id = a.Id, Counterparty = a.CreditorName, Concept = a.Description, ServiceId = a.TransportServiceId, ServiceCode = s.Code,
                   Amount = a.Amount, Paid = (decimal?)x.Paid ?? 0m, DueDate = a.DueDate, IsVoided = a.IsVoided, Currency = a.Currency, CreatedAt = a.CreatedAt
               };
    }

    public async Task<AccountReport> AccountsAsync(bool receivable, AccountReportQuery q, DateOnly today, CancellationToken ct)
    {
        var found = AccountRows(receivable);
        if (q.Search is { } search) found = found.Where(x => x.Counterparty.Contains(search) || x.Concept.Contains(search) || x.ServiceCode != null && x.ServiceCode.Contains(search));
        if (q.Currency.HasValue) found = found.Where(x => x.Currency == q.Currency.Value);
        if (q.DueFrom.HasValue) found = found.Where(x => x.DueDate >= q.DueFrom.Value);
        if (q.DueTo.HasValue) found = found.Where(x => x.DueDate <= q.DueTo.Value);
        if (q.Overdue.HasValue) found = found.Where(x => (!x.IsVoided && x.Amount > x.Paid && x.DueDate < today) == q.Overdue.Value);
        found = q.Status switch
        {
            FinancialStatus.Voided => found.Where(x => x.IsVoided),
            FinancialStatus.Pending => found.Where(x => !x.IsVoided && x.Paid == 0),
            FinancialStatus.PartiallyPaid => found.Where(x => !x.IsVoided && x.Paid > 0 && x.Paid < x.Amount),
            FinancialStatus.Paid => found.Where(x => !x.IsVoided && x.Paid >= x.Amount),
            _ => found
        };
        var count = await found.CountAsync(ct);
        var totals = await found.Where(x => !x.IsVoided).GroupBy(x => x.Currency).Select(g => new
        {
            Currency = g.Key, Count = g.Count(), Original = g.Sum(x => x.Amount), Paid = g.Sum(x => x.Paid),
            Overdue = g.Sum(x => x.DueDate < today ? x.Amount - x.Paid : 0m)
        }).ToListAsync(ct);
        var rows = await found.OrderBy(x => x.IsVoided).ThenBy(x => x.DueDate == null).ThenBy(x => x.DueDate).ThenByDescending(x => x.CreatedAt).ThenBy(x => x.Id)
            .Skip((q.Page - 1) * q.PageSize).Take(q.PageSize).ToListAsync(ct);
        return new(rows.Select(x => new AccountReportItem(x.Id, x.Counterparty, x.Concept, x.ServiceId, x.ServiceCode, x.Amount, x.Paid,
                x.IsVoided ? 0m : x.Amount - x.Paid, x.DueDate, !x.IsVoided && x.Amount > x.Paid && x.DueDate < today,
                FinancialManagement.Status(x.IsVoided, x.Amount, x.Paid), x.Currency)).ToArray(),
            q.Page, q.PageSize, count, totals.OrderBy(x => x.Currency).Select(x => new AccountReportTotal(x.Currency, x.Count, x.Original, x.Paid, x.Original - x.Paid, x.Overdue)).ToArray());
    }
}
