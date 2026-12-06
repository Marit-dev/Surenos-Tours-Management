using Microsoft.AspNetCore.Mvc;
using SurenosTours.Api.Security;
using SurenosTours.Application.Finance;
using SurenosTours.Application.Reporting;
using SurenosTours.Application.Security;
using SurenosTours.Domain.Enums;

namespace SurenosTours.Api.Reporting;

// Read-only endpoints. Both roles hold ReadReports; the API computes every indicator and total.
internal static class ReportingEndpoints
{
    private static RouteHandlerBuilder Responses<T>(RouteHandlerBuilder endpoint) => endpoint.Produces<T>(200)
        .ProducesProblem(400).ProducesProblem(401).ProducesProblem(403).ProducesProblem(503);

    public static void MapReportingEndpoints(this WebApplication app)
    {
        var dashboard = app.MapGroup("/api/dashboard").WithTags("dashboard").RequireAuthorization(SecurityPolicies.ReadReports).AddEndpointFilter<CsrfFilter>();
        Responses<DashboardResponse>(dashboard.MapGet("/summary", async (DateOnly? from, DateOnly? to, Currency? currency, [FromServices] ReportingQueries reports, CancellationToken ct) =>
            ApiResults.From(await reports.DashboardAsync(new(from, to, currency), ct))))
            .WithSummary("Indicadores operativos y financieros del período, separados por moneda.")
            .WithDescription("from/to son fechas de calendario de República Dominicana (AAAA-MM-DD, ambas inclusive); por defecto, el mes actual. Los saldos pendientes y vencidos representan la situación actual.");

        var reports = app.MapGroup("/api/reports").WithTags("reports").RequireAuthorization(SecurityPolicies.ReadReports).AddEndpointFilter<CsrfFilter>();
        Responses<ServiceReport>(reports.MapGet("/services", async (int? page, int? pageSize, string? search, ServiceStatus? status, Guid? customerId,
            Currency? currency, DateOnly? from, DateOnly? to, [FromServices] ReportingQueries queries, CancellationToken ct) =>
            ApiResults.From(await queries.ServicesAsync(new(page ?? 1, pageSize ?? 20, search, status, customerId, currency, from, to), ct))))
            .WithSummary("Servicios por fecha programada de ida; cada servicio aparece una sola vez.");
        Responses<CashFlowReport>(reports.MapGet("/cash-flow", async (Currency? currency, DateOnly? from, DateOnly? to, int? page, int? pageSize, string? search,
            MovementType? type, [FromServices] ReportingQueries queries, CancellationToken ct) =>
            ApiResults.From(await queries.CashFlowAsync(new(currency, from, to, page ?? 1, pageSize ?? 20, search, type), ct))))
            .WithSummary("Ingresos, gastos y flujo neto registrados de una sola moneda; excluye movimientos anulados.");
        foreach (var receivable in new[] { true, false })
            Responses<AccountReport>(reports.MapGet(receivable ? "/accounts-receivable" : "/accounts-payable", async (int? page, int? pageSize, string? search,
                Currency? currency, FinancialStatus? status, bool? overdue, DateOnly? dueFrom, DateOnly? dueTo, [FromServices] ReportingQueries queries, CancellationToken ct) =>
                ApiResults.From(await queries.AccountsAsync(receivable, new(page ?? 1, pageSize ?? 20, search, currency, status, overdue, dueFrom, dueTo), ct))))
                .WithSummary(receivable ? "Cuentas por cobrar con saldos derivados y totales por moneda." : "Cuentas por pagar con saldos derivados y totales por moneda.");
    }
}
