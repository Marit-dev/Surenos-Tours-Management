using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using SurenosTours.Application.Finance;
using SurenosTours.Application.Reporting;
using SurenosTours.Application.Security;
using SurenosTours.Domain.Entities;
using SurenosTours.Domain.Enums;
using SurenosTours.Infrastructure.Identity;
using Xunit;

namespace SurenosTours.IntegrationTests;

// Synthetic data only, in a temporary database created and dropped by the fixture.
public sealed class ReportingTests : IAsyncLifetime
{
    private readonly SqlServerDatabaseFixture database = new();
    private AuthenticationTestFactory factory = null!;
    private readonly string secret = Guid.NewGuid().ToString("N") + "!aA9";
    private const string March = "from=2031-03-01&to=2031-03-31";
    private Guid roundTrip, revised, cancelledReceivable, customer;

    public async Task InitializeAsync()
    {
        if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("SURENOS_TEST_SQLSERVER"))) return;
        await database.InitializeAsync();
        try
        {
            factory = new AuthenticationTestFactory(database.ConnectionString);
            await using var scope = factory.Services.CreateAsyncScope();
            var result = await scope.ServiceProvider.GetRequiredService<ISecurityInitializer>().BootstrapAdministratorAsync(new BootstrapAdministratorRequest
                { Email = "reports@example.test", DisplayName = "Reportes de prueba", Password = secret }, default);
            Assert.True(result.Succeeded);
        }
        catch { await DisposeAsync(); throw; }
    }
    public async Task DisposeAsync() { if (factory is not null) await factory.DisposeAsync(); await database.DisposeAsync(); }

    private static DateTimeOffset At(string local) => DateTimeOffset.Parse(local + "-04:00");

    private async Task Seed()
    {
        await using var db = database.CreateContext();
        var c = new Customer("Cliente", "Reporte prueba", "000"); var inactive = new Customer("Cliente", "Inactivo prueba", "000"); inactive.Deactivate();
        var d = new Driver("Conductor", "Prueba", "000", "TEST"); var v = new Vehicle("TEST-REP", "Prueba", 10);
        var fuel = new ExpenseCategory("Combustible prueba"); var upkeep = new ExpenseCategory("Mantenimiento prueba");
        customer = c.Id;

        // S1: round trip, confirmed, counted once. Its receivable is overdue (calendar 2020).
        var s1 = new TransportService("REP-001", c.Id, TripType.RoundTrip, 2, 1000, Currency.DOP, "Origen", "Destino", At("2031-03-10T10:00:00"), At("2031-03-10T12:00:00"));
        s1.AddLeg(LegType.Return, "Destino", "Origen", At("2031-03-12T10:00:00"), At("2031-03-12T12:00:00"));
        foreach (var leg in s1.Itinerary()) leg.Assign(d, v);
        s1.Confirm(); roundTrip = s1.Id;
        var ar1 = new AccountReceivable(s1, new DateOnly(2020, 1, 1));
        var collection = IncomeTransaction.ForAccount(ar1, 300, PaymentMethod.Cash, At("2031-03-08T10:00:00"), "Cobro prueba");
        var voidedCollection = IncomeTransaction.ForAccount(ar1, 200, PaymentMethod.Cash, At("2031-03-09T10:00:00"), "Cobro anulado prueba"); voidedCollection.Void("Prueba");

        // S2: one way USD, pending. S3: round trip revised to one way, keeps a retired return draft.
        var s2 = new TransportService("REP-002", c.Id, TripType.OneWay, 1, 50, Currency.USD, "Origen", "Destino", At("2031-03-15T10:00:00"), At("2031-03-15T11:00:00"));
        var s3 = new TransportService("REP-003", c.Id, TripType.RoundTrip, 1, 400, Currency.DOP, "Origen", "Destino", At("2031-03-20T10:00:00"), At("2031-03-20T11:00:00"));
        s3.AddLeg(LegType.Return, "Destino", "Origen", At("2031-03-21T10:00:00"), At("2031-03-21T11:00:00"));
        s3.Revise(c.Id, TripType.OneWay, 1, 400, Currency.DOP, [new LegSchedule(LegType.Outbound, "Origen", "Destino", At("2031-03-20T10:00:00"), At("2031-03-20T11:00:00"))]);
        revised = s3.Id;

        // S4: confirmed then cancelled; its receivable is voided and leaves every obligation total.
        var s4 = new TransportService("REP-004", c.Id, TripType.OneWay, 1, 200, Currency.DOP, "Origen", "Destino", At("2031-03-25T10:00:00"), At("2031-03-25T11:00:00"));
        foreach (var leg in s4.Itinerary()) leg.Assign(d, v);
        s4.Confirm(); var ar4 = new AccountReceivable(s4, new DateOnly(2020, 1, 1)); s4.Cancel(); ar4.Void("Servicio cancelado prueba");
        cancelledReceivable = ar4.Id;

        // S5: outside the March period.
        var s5 = new TransportService("REP-005", c.Id, TripType.OneWay, 1, 100, Currency.DOP, "Origen", "Destino", At("2031-04-05T10:00:00"), At("2031-04-05T11:00:00"));

        var income = IncomeTransaction.Standalone(150, Currency.DOP, PaymentMethod.Cash, At("2031-03-05T10:00:00"), "Ingreso prueba");
        // 23:30 in Santo Domingo is already April 1 in UTC: it belongs to the Dominican calendar day of March 31.
        var lateIncome = IncomeTransaction.Standalone(20, Currency.USD, PaymentMethod.Card, At("2031-03-31T23:30:00"), "Ingreso tardío prueba");
        var expense = ExpenseTransaction.Standalone(80, Currency.DOP, fuel.Id, PaymentMethod.Cash, At("2031-03-06T10:00:00"), "Gasto prueba");
        var voidedExpense = ExpenseTransaction.Standalone(999, Currency.DOP, upkeep.Id, PaymentMethod.Cash, At("2031-03-06T11:00:00"), "Gasto anulado prueba"); voidedExpense.Void("Prueba");
        var ap1 = new AccountPayable("Acreedor prueba", "Obligación vencida prueba", 500, Currency.DOP, new DateOnly(2020, 1, 1));
        var payment = ExpenseTransaction.ForAccount(ap1, 100, upkeep.Id, PaymentMethod.BankTransfer, At("2031-03-07T10:00:00"), "Pago prueba");
        var ap2 = new AccountPayable("Acreedor prueba", "Obligación USD prueba", 30, Currency.USD, new DateOnly(2099, 1, 1));
        var ap3 = new AccountPayable("Acreedor prueba", "Obligación anulada prueba", 70, Currency.USD); ap3.Void("Prueba");

        db.AddRange(c, inactive, d, v, fuel, upkeep, s1, s2, s3, s4, s5, ar1, ar4, collection, voidedCollection, income, lateIncome, expense, voidedExpense, ap1, payment, ap2, ap3);
        await db.SaveChangesAsync();
    }

    private async Task<BrowserSession> Login(bool staff = false)
    {
        var session = new BrowserSession(factory); using var signed = await session.LoginAsync("reports@example.test", secret); Assert.Equal(HttpStatusCode.OK, signed.StatusCode);
        if (!staff) return session;
        var email = Guid.NewGuid().ToString("N") + "@example.test"; var password = Guid.NewGuid().ToString("N") + "!aA9";
        using var created = await session.SendAsync(HttpMethod.Post, "/api/users", new CreateUserRequest { DisplayName = "Personal de prueba", Email = email, Password = password, Role = SecurityRoles.Administrative });
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        session.Dispose(); var employee = new BrowserSession(factory); using var login = await employee.LoginAsync(email, password); Assert.Equal(HttpStatusCode.OK, login.StatusCode); return employee;
    }
    private static async Task<T> Get<T>(BrowserSession s, string path)
    {
        using var r = await s.Client.GetAsync(path);
        Assert.True(r.StatusCode == HttpStatusCode.OK, $"Expected OK, got {r.StatusCode}: {await r.Content.ReadAsStringAsync()}");
        return (await r.Content.ReadFromJsonAsync<T>())!;
    }
    private static int Status(OperationalSummary o, ServiceStatus status, bool period = true) => (period ? o.PeriodByStatus : o.CurrentByStatus).Single(x => x.Status == status).Count;

    [SqlServerFact]
    public async Task Dashboard_on_empty_database_returns_zeros_for_both_currencies()
    {
        using var s = await Login();
        var d = await Get<DashboardResponse>(s, "/api/dashboard/summary?" + March);
        Assert.Equal(0, d.Operations.PeriodServices); Assert.Equal(0, d.Operations.UpcomingLegs);
        Assert.Equal(new[] { Currency.DOP, Currency.USD }, d.Finance.Select(x => x.Currency));
        Assert.All(d.Finance, x => Assert.True(x.Income == 0 && x.Expense == 0 && x.NetCashFlow == 0 && x.ReceivableOutstanding == 0 && x.PayableOutstanding == 0));
        Assert.Equal(ReportGranularity.Day, d.Granularity); Assert.All(d.CashFlow, x => Assert.Equal(31, x.Points.Count));
        Assert.Empty(d.ExpensesByCategory); Assert.Empty(d.RecentServices); Assert.Empty(d.RecentMovements); Assert.Empty(d.UpcomingLegs);
    }

    [SqlServerFact]
    public async Task Dashboard_counts_services_once_and_separates_currencies_without_voided_records()
    {
        await Seed();
        using var s = await Login(true);
        var d = await Get<DashboardResponse>(s, "/api/dashboard/summary?" + March);
        var o = d.Operations;
        Assert.Equal(4, o.PeriodServices);
        Assert.Equal(2, Status(o, ServiceStatus.Pending)); Assert.Equal(1, Status(o, ServiceStatus.Confirmed)); Assert.Equal(1, Status(o, ServiceStatus.Cancelled));
        Assert.Equal(3, Status(o, ServiceStatus.Pending, false)); Assert.Equal(5, o.CurrentByStatus.Sum(x => x.Count));
        Assert.Equal((1, 1, 1), (o.ActiveCustomers, o.ActiveDrivers, o.ActiveVehicles));
        // S1 outbound + return, S2, S3 outbound only (retired return excluded), S5. Cancelled S4 excluded.
        Assert.Equal(5, o.UpcomingLegs);
        Assert.Single(d.UpcomingLegs, x => x.ServiceId == revised);
        Assert.Equal(2, d.UpcomingLegs.Count(x => x.ServiceId == roundTrip));

        var dop = d.Finance.Single(x => x.Currency == Currency.DOP); var usd = d.Finance.Single(x => x.Currency == Currency.USD);
        Assert.Equal((450m, 180m, 270m), (dop.Income, dop.Expense, dop.NetCashFlow));
        Assert.Equal((700m, 700m, 1), (dop.ReceivableOutstanding, dop.ReceivableOverdue, dop.OverdueReceivables));
        Assert.Equal((400m, 400m, 1), (dop.PayableOutstanding, dop.PayableOverdue, dop.OverduePayables));
        Assert.Equal((20m, 0m, 20m), (usd.Income, usd.Expense, usd.NetCashFlow));
        Assert.Equal((0m, 30m, 0m), (usd.ReceivableOutstanding, usd.PayableOutstanding, usd.PayableOverdue));

        var dopSeries = d.CashFlow.Single(x => x.Currency == Currency.DOP).Points;
        Assert.Equal(450m, dopSeries.Sum(x => x.Income)); Assert.Equal(180m, dopSeries.Sum(x => x.Expense));
        Assert.Equal(300m, dopSeries.Single(x => x.Start == new DateOnly(2031, 3, 8)).Income);
        Assert.Equal(20m, d.CashFlow.Single(x => x.Currency == Currency.USD).Points.Single(x => x.Start == new DateOnly(2031, 3, 31)).Income);
        Assert.Equal(new[] { ("Mantenimiento prueba", 100m), ("Combustible prueba", 80m) }, d.ExpensesByCategory.Select(x => (x.CategoryName, x.Amount)));
        Assert.DoesNotContain(d.RecentMovements, x => x.Description.Contains("anulado"));
        Assert.Equal(5, d.RecentServices.Count);

        var usdOnly = await Get<DashboardResponse>(s, "/api/dashboard/summary?" + March + "&currency=2");
        Assert.Equal(Currency.USD, Assert.Single(usdOnly.Finance).Currency);
        Assert.Empty(usdOnly.ExpensesByCategory);
        Assert.All(usdOnly.RecentMovements, x => Assert.Equal(Currency.USD, x.Currency));
    }

    [SqlServerFact]
    public async Task Dashboard_periods_follow_the_dominican_calendar()
    {
        await Seed();
        using var s = await Login();
        var april = await Get<DashboardResponse>(s, "/api/dashboard/summary?from=2031-04-01&to=2031-04-30");
        Assert.Equal(1, april.Operations.PeriodServices);
        Assert.Equal(0m, april.Finance.Single(x => x.Currency == Currency.USD).Income);
        Assert.Equal(700m, april.Finance.Single(x => x.Currency == Currency.DOP).ReceivableOutstanding);
        var year = await Get<DashboardResponse>(s, "/api/dashboard/summary?from=2031-01-01&to=2031-12-31");
        Assert.Equal(ReportGranularity.Month, year.Granularity);
        Assert.Equal(12, year.CashFlow[0].Points.Count);
        Assert.Equal(450m, year.CashFlow.Single(x => x.Currency == Currency.DOP).Points.Single(x => x.Start == new DateOnly(2031, 3, 1)).Income);
        foreach (var bad in new[] { "from=2031-03-31&to=2031-03-01", "from=2020-01-01&to=2031-01-01", "from=invalid", "currency=9", "from=9999-12-31", "to=9999-12-31" })
        { using var r = await s.Client.GetAsync("/api/dashboard/summary?" + bad); Assert.Equal(HttpStatusCode.BadRequest, r.StatusCode); }
    }

    [SqlServerFact]
    public async Task Service_report_filters_and_totals_do_not_depend_on_pagination()
    {
        await Seed();
        using var s = await Login();
        var all = await Get<ServiceReport>(s, "/api/reports/services?" + March);
        Assert.Equal(4, all.TotalCount); Assert.Single(all.Items, x => x.Id == roundTrip);
        var dop = all.Totals.Single(x => x.Currency == Currency.DOP);
        Assert.Equal((3, 1, 1400m), (dop.Count, dop.CancelledCount, dop.AgreedAmount));
        var page = await Get<ServiceReport>(s, "/api/reports/services?" + March + "&pageSize=1&page=2");
        Assert.Single(page.Items); Assert.Equal(4, page.TotalCount); Assert.Equal(all.Totals, page.Totals);
        var filtered = await Get<ServiceReport>(s, $"/api/reports/services?status=1&currency=1&customerId={customer}&search=REP");
        Assert.Equal(new[] { "REP-005", "REP-003" }, filtered.Items.Select(x => x.Code));
        var none = await Get<ServiceReport>(s, "/api/reports/services?search=inexistente");
        Assert.Empty(none.Items); Assert.Empty(none.Totals);
    }

    [SqlServerFact]
    public async Task Cash_flow_report_requires_a_currency_and_totals_the_whole_filtered_set()
    {
        await Seed();
        using var s = await Login();
        using (var missing = await s.Client.GetAsync("/api/reports/cash-flow?" + March)) Assert.Equal(HttpStatusCode.BadRequest, missing.StatusCode);
        var report = await Get<CashFlowReport>(s, "/api/reports/cash-flow?currency=1&" + March);
        Assert.Equal((450m, 180m, 270m, 2, 2, 4), (report.Income, report.Expense, report.NetCashFlow, report.IncomeCount, report.ExpenseCount, report.TotalCount));
        Assert.Equal(report.Items.OrderByDescending(x => x.OccurredAt).Select(x => x.Id), report.Items.Select(x => x.Id));
        var second = await Get<CashFlowReport>(s, "/api/reports/cash-flow?currency=1&pageSize=1&page=2&" + March);
        Assert.Single(second.Items); Assert.Equal(report.Items[1].Id, second.Items[0].Id); Assert.Equal(270m, second.NetCashFlow);
        var expenses = await Get<CashFlowReport>(s, "/api/reports/cash-flow?currency=1&type=2&" + March);
        Assert.Equal((0m, 180m, 2), (expenses.Income, expenses.Expense, expenses.TotalCount));
        Assert.Contains(expenses.Items, x => x.CategoryName == "Mantenimiento prueba" && x.AccountId != null);
        var usd = await Get<CashFlowReport>(s, "/api/reports/cash-flow?currency=2&" + March);
        Assert.Equal(20m, usd.Income); Assert.All(usd.Items, x => Assert.Equal(MovementType.Income, x.Type));
    }

    [SqlServerFact]
    public async Task Account_reports_derive_balances_and_exclude_voided_accounts_from_totals()
    {
        await Seed();
        using var s = await Login(true);
        var receivables = await Get<AccountReport>(s, "/api/reports/accounts-receivable");
        Assert.Equal(2, receivables.TotalCount);
        var open = receivables.Items.Single(x => x.ServiceId == roundTrip);
        Assert.Equal((1000m, 300m, 700m, true, FinancialStatus.PartiallyPaid), (open.OriginalAmount, open.TotalPaid, open.OutstandingBalance, open.IsOverdue, open.Status));
        Assert.Equal(FinancialStatus.Voided, receivables.Items.Single(x => x.Id == cancelledReceivable).Status);
        var total = Assert.Single(receivables.Totals);
        Assert.Equal((Currency.DOP, 1, 1000m, 300m, 700m, 700m), (total.Currency, total.Count, total.OriginalAmount, total.TotalPaid, total.OutstandingBalance, total.OverdueBalance));
        var paged = await Get<AccountReport>(s, "/api/reports/accounts-receivable?pageSize=1&page=2");
        Assert.Equal(receivables.Totals, paged.Totals);
        Assert.Single((await Get<AccountReport>(s, "/api/reports/accounts-receivable?status=4")).Items);

        var payables = await Get<AccountReport>(s, "/api/reports/accounts-payable");
        Assert.Equal(3, payables.TotalCount);
        var dop = payables.Totals.Single(x => x.Currency == Currency.DOP); var usd = payables.Totals.Single(x => x.Currency == Currency.USD);
        Assert.Equal((500m, 100m, 400m, 400m), (dop.OriginalAmount, dop.TotalPaid, dop.OutstandingBalance, dop.OverdueBalance));
        Assert.Equal((1, 30m, 0m, 30m, 0m), (usd.Count, usd.OriginalAmount, usd.TotalPaid, usd.OutstandingBalance, usd.OverdueBalance));
        var overdue = await Get<AccountReport>(s, "/api/reports/accounts-payable?overdue=true");
        Assert.Equal("Obligación vencida prueba", Assert.Single(overdue.Items).Concept);
        using var bad = await s.Client.GetAsync("/api/reports/accounts-payable?dueFrom=2031-02-01&dueTo=2031-01-01");
        Assert.Equal(HttpStatusCode.BadRequest, bad.StatusCode);
    }

    [SqlServerFact]
    public async Task Reports_keep_decimal_cents_in_sql_aggregates()
    {
        await using (var db = database.CreateContext())
        {
            var category = new ExpenseCategory("Centavos de prueba");
            db.AddRange(category,
                IncomeTransaction.Standalone(10.10m, Currency.DOP, PaymentMethod.Cash, At("2031-03-31T23:30:00"), "Centavos A"),
                IncomeTransaction.Standalone(0.20m, Currency.DOP, PaymentMethod.Cash, At("2031-03-31T23:45:00"), "Centavos B"),
                ExpenseTransaction.Standalone(0.10m, Currency.DOP, category.Id, PaymentMethod.Cash, At("2031-03-31T23:50:00"), "Centavos gasto"));
            await db.SaveChangesAsync();
        }
        using var s = await Login();
        var dashboard = await Get<DashboardResponse>(s, "/api/dashboard/summary?" + March);
        var summary = dashboard.Finance.Single(x => x.Currency == Currency.DOP);
        Assert.Equal((10.30m, 0.10m, 10.20m), (summary.Income, summary.Expense, summary.NetCashFlow));
        var point = dashboard.CashFlow.Single(x => x.Currency == Currency.DOP).Points.Single(x => x.Start == new DateOnly(2031, 3, 31));
        Assert.Equal((10.30m, 0.10m), (point.Income, point.Expense));
        var report = await Get<CashFlowReport>(s, "/api/reports/cash-flow?currency=1&pageSize=1&page=2&" + March);
        Assert.Equal((10.30m, 0.10m, 10.20m, 3), (report.Income, report.Expense, report.NetCashFlow, report.TotalCount));
    }

    [SqlServerFact]
    public async Task All_reporting_endpoints_allow_staff_and_reject_a_session_without_reporting_roles()
    {
        var paths = new[] { "/api/dashboard/summary", "/api/reports/services", "/api/reports/cash-flow?currency=1", "/api/reports/accounts-receivable", "/api/reports/accounts-payable" };
        using var staff = await Login(true);
        foreach (var path in paths) { using var response = await staff.Client.GetAsync(path); Assert.Equal(HttpStatusCode.OK, response.StatusCode); }
        var email = Guid.NewGuid().ToString("N") + "@example.test";
        var password = Guid.NewGuid().ToString("N") + "!aA9";
        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            var user = new ApplicationUser { Id = Guid.NewGuid(), Email = email, UserName = email, DisplayName = "Sin permisos de prueba", IsActive = true };
            Assert.True((await users.CreateAsync(user, password)).Succeeded);
        }
        using var noRole = new BrowserSession(factory);
        using var login = await noRole.LoginAsync(email, password);
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        foreach (var path in paths) { using var response = await noRole.Client.GetAsync(path); Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode); }
    }

    [SqlServerFact]
    public async Task Reports_require_an_authenticated_session()
    {
        using var anonymous = factory.NewClient();
        foreach (var path in new[] { "/api/dashboard/summary", "/api/reports/services", "/api/reports/cash-flow?currency=1", "/api/reports/accounts-receivable", "/api/reports/accounts-payable" })
        {
            using var r = await anonymous.GetAsync(path);
            Assert.Equal(HttpStatusCode.Unauthorized, r.StatusCode);
        }
    }
}
