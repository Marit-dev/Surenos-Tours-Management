using SurenosTours.Application.Finance;
using SurenosTours.Domain.Enums;

namespace SurenosTours.Application.Reporting;

public enum MovementType { Income = 1, Expense = 2 }
public enum ReportGranularity { Day = 1, Month = 2 }

// Calendar period of República Dominicana converted to a half-open UTC interval [Start, End).
public sealed record ReportPeriod(DateOnly From, DateOnly To, DateTimeOffset Start, DateTimeOffset End);

public sealed record DashboardQuery(DateOnly? From = null, DateOnly? To = null, Currency? Currency = null);
public sealed record StatusCount(ServiceStatus Status, int Count);
public sealed record OperationalSummary(int PeriodServices, IReadOnlyList<StatusCount> PeriodByStatus, IReadOnlyList<StatusCount> CurrentByStatus,
    int ActiveCustomers, int ActiveDrivers, int ActiveVehicles, int UpcomingLegs);
// Every amount belongs to a single currency. Currencies are never added together or converted.
public sealed record CurrencySummary(Currency Currency, decimal Income, decimal Expense, decimal NetCashFlow,
    decimal ReceivableOutstanding, decimal ReceivableOverdue, int OverdueReceivables,
    decimal PayableOutstanding, decimal PayableOverdue, int OverduePayables);
public sealed record CashFlowPoint(DateOnly Start, decimal Income, decimal Expense);
public sealed record CashFlowSeries(Currency Currency, IReadOnlyList<CashFlowPoint> Points);
public sealed record CategoryTotal(Guid CategoryId, string CategoryName, Currency Currency, decimal Amount);
public sealed record UpcomingLegItem(Guid ServiceId, string ServiceCode, LegType LegType, string Origin, string Destination,
    DateTimeOffset DepartureAt, ServiceLegStatus Status);
public sealed record RecentServiceItem(Guid Id, string Code, string CustomerName, TripType TripType, ServiceStatus Status,
    DateTimeOffset ScheduledAt, decimal AgreedAmount, Currency Currency);
public sealed record RecentMovementItem(Guid Id, MovementType Type, decimal Amount, Currency Currency, DateTimeOffset OccurredAt,
    string Description, Guid? ServiceId, string? ServiceCode, string? CategoryName, Guid? AccountId);
public sealed record DashboardResponse(DateOnly From, DateOnly To, DateOnly Today, ReportGranularity Granularity, DateTimeOffset GeneratedAt,
    OperationalSummary Operations, IReadOnlyList<CurrencySummary> Finance, IReadOnlyList<CashFlowSeries> CashFlow,
    IReadOnlyList<CategoryTotal> ExpensesByCategory, IReadOnlyList<UpcomingLegItem> UpcomingLegs,
    IReadOnlyList<RecentServiceItem> RecentServices, IReadOnlyList<RecentMovementItem> RecentMovements);

public sealed record ServiceReportQuery(int Page = 1, int PageSize = 20, string? Search = null, ServiceStatus? Status = null,
    Guid? CustomerId = null, Currency? Currency = null, DateOnly? From = null, DateOnly? To = null);
public sealed record ServiceReportItem(Guid Id, string Code, Guid CustomerId, string CustomerName, TripType TripType,
    DateTimeOffset ScheduledAt, ServiceStatus Status, decimal AgreedAmount, Currency Currency);
// AgreedAmount excludes cancelled services; CancelledCount reports them separately.
public sealed record ServiceReportTotal(Currency Currency, int Count, int CancelledCount, decimal AgreedAmount);
public sealed record ServiceReport(IReadOnlyList<ServiceReportItem> Items, int Page, int PageSize, int TotalCount, IReadOnlyList<ServiceReportTotal> Totals);

public sealed record CashFlowReportQuery(Currency? Currency = null, DateOnly? From = null, DateOnly? To = null, int Page = 1, int PageSize = 20,
    string? Search = null, MovementType? Type = null);
public sealed record CashFlowReportItem(Guid Id, MovementType Type, decimal Amount, PaymentMethod PaymentMethod, DateTimeOffset OccurredAt,
    string Description, Guid? ServiceId, string? ServiceCode, string? CategoryName, Guid? AccountId);
public sealed record CashFlowReport(DateOnly From, DateOnly To, Currency Currency, decimal Income, decimal Expense, decimal NetCashFlow,
    int IncomeCount, int ExpenseCount, IReadOnlyList<CashFlowReportItem> Items, int Page, int PageSize, int TotalCount);

public sealed record AccountReportQuery(int Page = 1, int PageSize = 20, string? Search = null, Currency? Currency = null,
    FinancialStatus? Status = null, bool? Overdue = null, DateOnly? DueFrom = null, DateOnly? DueTo = null);
public sealed record AccountReportItem(Guid Id, string Counterparty, string Concept, Guid? ServiceId, string? ServiceCode,
    decimal OriginalAmount, decimal TotalPaid, decimal OutstandingBalance, DateOnly? DueDate, bool IsOverdue, FinancialStatus Status, Currency Currency);
// Totals exclude voided accounts, which are not enforceable obligations.
public sealed record AccountReportTotal(Currency Currency, int Count, decimal OriginalAmount, decimal TotalPaid, decimal OutstandingBalance, decimal OverdueBalance);
public sealed record AccountReport(IReadOnlyList<AccountReportItem> Items, int Page, int PageSize, int TotalCount, IReadOnlyList<AccountReportTotal> Totals);

public interface IReportingRepository
{
    Task<DashboardResponse> DashboardAsync(ReportPeriod period, ReportGranularity granularity, Currency? currency, DateOnly today, DateTimeOffset now, CancellationToken ct);
    Task<ServiceReport> ServicesAsync(ServiceReportQuery query, ReportPeriod? period, CancellationToken ct);
    Task<CashFlowReport> CashFlowAsync(CashFlowReportQuery query, Currency currency, ReportPeriod period, CancellationToken ct);
    Task<AccountReport> AccountsAsync(bool receivable, AccountReportQuery query, DateOnly today, CancellationToken ct);
}
