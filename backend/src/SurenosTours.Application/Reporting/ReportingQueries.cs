using SurenosTours.Application.Finance;
using SurenosTours.Application.Security;
using SurenosTours.Domain.Enums;

namespace SurenosTours.Application.Reporting;

// Read-only use cases. The API is the authority for every indicator; nothing here writes data.
public sealed class ReportingQueries(IReportingRepository repository)
{
    public const int MaxPeriodDays = 1096;
    public const int DailySeriesMaxDays = 62;
    public const int CashFlowWindow = 10000;
    private static readonly TimeZoneInfo Zone = TimeZoneInfo.FindSystemTimeZoneById("America/Santo_Domingo");

    public static DateOnly Today => FinancialManagement.Today;

    // Local midnight of a Dominican calendar day as an explicit instant.
    public static DateTimeOffset Boundary(DateOnly day)
    {
        var local = day.ToDateTime(TimeOnly.MinValue, DateTimeKind.Unspecified);
        return new DateTimeOffset(local, Zone.GetUtcOffset(local)).ToUniversalTime();
    }

    // Offset used to bucket instants into Dominican calendar days. República Dominicana has no daylight saving time.
    public static int ZoneOffsetHours => (int)Zone.BaseUtcOffset.TotalHours;

    public static ReportGranularity GranularityOf(ReportPeriod period) =>
        period.To.DayNumber - period.From.DayNumber + 1 <= DailySeriesMaxDays ? ReportGranularity.Day : ReportGranularity.Month;

    // Missing bounds default to the current calendar month of República Dominicana.
    public static ReportPeriod? Period(DateOnly? from, DateOnly? to, DateOnly today)
    {
        // Validate supplied dates before AddMonths/AddDays, which can overflow near DateOnly.MaxValue.
        if (from is { Year: < 2000 or > 9998 } || to is { Year: < 2000 or > 9998 }) return null;
        var start = from ?? (to is { } end ? new DateOnly(end.Year, end.Month, 1) : new DateOnly(today.Year, today.Month, 1));
        var finish = to ?? (from is null ? new DateOnly(today.Year, today.Month, 1).AddMonths(1).AddDays(-1) : start.AddMonths(1).AddDays(-1));
        if (start.Year < 2000 || finish.Year > 9998 || start > finish || finish.DayNumber - start.DayNumber + 1 > MaxPeriodDays) return null;
        return new(start, finish, Boundary(start), Boundary(finish.AddDays(1)));
    }

    private static SecurityFailure Invalid(string message) => new(SecurityError.Validation, "validation_failed", message);
    private static bool Page(int page, int size, string? search) => page is >= 1 and <= 100000 && size is >= 1 and <= 100 && (search is null || search.Length <= 254);
    private static bool Valid(Currency? currency) => currency is null || Enum.IsDefined(currency.Value);
    private const string PeriodMessage = "Período no válido: usa fechas AAAA-MM-DD, inicio no posterior al final y un máximo de 1096 días.";

    public async Task<SecurityResult<DashboardResponse>> DashboardAsync(DashboardQuery q, CancellationToken ct)
    {
        var today = Today;
        if (!Valid(q.Currency)) return SecurityResult<DashboardResponse>.Fail(Invalid("Moneda no válida."));
        if (Period(q.From, q.To, today) is not { } period) return SecurityResult<DashboardResponse>.Fail(Invalid(PeriodMessage));
        return SecurityResult<DashboardResponse>.Ok(await repository.DashboardAsync(period, GranularityOf(period), q.Currency, today, DateTimeOffset.UtcNow, ct));
    }

    public async Task<SecurityResult<ServiceReport>> ServicesAsync(ServiceReportQuery q, CancellationToken ct)
    {
        if (!Page(q.Page, q.PageSize, q.Search) || q.CustomerId == Guid.Empty || !Valid(q.Currency) || q.Status.HasValue && !Enum.IsDefined(q.Status.Value))
            return SecurityResult<ServiceReport>.Fail(Invalid("Filtros o paginación no válidos."));
        ReportPeriod? period = null;
        if (q.From.HasValue || q.To.HasValue)
        {
            period = Period(q.From, q.To, Today);
            if (period is null) return SecurityResult<ServiceReport>.Fail(Invalid(PeriodMessage));
        }
        return SecurityResult<ServiceReport>.Ok(await repository.ServicesAsync(q with { Search = Clean(q.Search) }, period, ct));
    }

    public async Task<SecurityResult<CashFlowReport>> CashFlowAsync(CashFlowReportQuery q, CancellationToken ct)
    {
        if (q.Currency is null || !Valid(q.Currency))
            return SecurityResult<CashFlowReport>.Fail(Invalid("Selecciona una moneda: el flujo de efectivo nunca combina DOP y USD."));
        // The combined detail merges two ordered windows; deep pages are bounded to keep the merge small.
        if (!Page(q.Page, q.PageSize, q.Search) || q.Page * q.PageSize > CashFlowWindow || q.Type.HasValue && !Enum.IsDefined(q.Type.Value))
            return SecurityResult<CashFlowReport>.Fail(Invalid("Filtros o paginación no válidos."));
        if (Period(q.From, q.To, Today) is not { } period) return SecurityResult<CashFlowReport>.Fail(Invalid(PeriodMessage));
        return SecurityResult<CashFlowReport>.Ok(await repository.CashFlowAsync(q with { Search = Clean(q.Search) }, q.Currency.Value, period, ct));
    }

    public async Task<SecurityResult<AccountReport>> AccountsAsync(bool receivable, AccountReportQuery q, CancellationToken ct)
    {
        if (!Page(q.Page, q.PageSize, q.Search) || !Valid(q.Currency) || q.Status.HasValue && !Enum.IsDefined(q.Status.Value)
            || q.DueFrom.HasValue && q.DueTo.HasValue && q.DueFrom > q.DueTo)
            return SecurityResult<AccountReport>.Fail(Invalid("Filtros financieros o paginación no válidos."));
        return SecurityResult<AccountReport>.Ok(await repository.AccountsAsync(receivable, q with { Search = Clean(q.Search) }, Today, ct));
    }

    private static string? Clean(string? search) => string.IsNullOrWhiteSpace(search) ? null : search.Trim();
}
