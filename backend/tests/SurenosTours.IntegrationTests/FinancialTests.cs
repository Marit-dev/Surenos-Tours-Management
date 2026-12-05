using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SurenosTours.Application.Administration;
using SurenosTours.Application.Finance;
using SurenosTours.Application.Security;
using SurenosTours.Application.Transport;
using SurenosTours.Domain.Entities;
using SurenosTours.Domain.Enums;
using Xunit;

namespace SurenosTours.IntegrationTests;

public sealed class FinancialTests : IAsyncLifetime
{
    private readonly SqlServerDatabaseFixture database = new();
    private AuthenticationTestFactory factory = null!;
    private readonly string secret = Guid.NewGuid().ToString("N") + "!aA9";
    private Guid customer, driver, vehicle, category;
    private static readonly DateTimeOffset Time = DateTimeOffset.Parse("2031-01-01T10:00:00-04:00");
    public async Task InitializeAsync()
    {
        if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("SURENOS_TEST_SQLSERVER"))) return;
        await database.InitializeAsync();
        try
        {
            factory = new AuthenticationTestFactory(database.ConnectionString);
            await using var scope = factory.Services.CreateAsyncScope();
            var result = await scope.ServiceProvider.GetRequiredService<ISecurityInitializer>().BootstrapAdministratorAsync(new BootstrapAdministratorRequest { Email = "finance@example.test", DisplayName = "Finanzas de prueba", Password = secret }, default);
            Assert.True(result.Succeeded);
            await using var db = database.CreateContext();
            var c = new Customer("Cliente", "Financiero de prueba", "000"); var d = new Driver("Conductor", "Prueba", "000", "TEST"); var v = new Vehicle("TEST", "Prueba", 10); var e = new ExpenseCategory("Categoría de prueba");
            customer = c.Id; driver = d.Id; vehicle = v.Id; category = e.Id; db.AddRange(c, d, v, e); await db.SaveChangesAsync();
        }
        catch { await DisposeAsync(); throw; }
    }
    public async Task DisposeAsync() { if (factory is not null) await factory.DisposeAsync(); await database.DisposeAsync(); }
    private async Task<BrowserSession> Login(bool staff = false)
    {
        var session = new BrowserSession(factory); using var signed = await session.LoginAsync("finance@example.test", secret); Assert.Equal(HttpStatusCode.OK, signed.StatusCode);
        if (!staff) return session;
        var email = Guid.NewGuid().ToString("N") + "@example.test"; var password = Guid.NewGuid().ToString("N") + "!aA9";
        using var created = await session.SendAsync(HttpMethod.Post, "/api/users", new CreateUserRequest { DisplayName = "Personal de prueba", Email = email, Password = password, Role = SecurityRoles.Administrative }); Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        session.Dispose(); var employee = new BrowserSession(factory); using var login = await employee.LoginAsync(email, password); Assert.Equal(HttpStatusCode.OK, login.StatusCode); return employee;
    }
    private static async Task<T> Body<T>(HttpResponseMessage r, HttpStatusCode expected = HttpStatusCode.OK)
    { Assert.True(r.StatusCode == expected, $"Expected {expected}, got {r.StatusCode}: {await r.Content.ReadAsStringAsync()}"); return (await r.Content.ReadFromJsonAsync<T>())!; }
    private static async Task<FinancialWriteResponse> Post(BrowserSession s, string path, object body, HttpStatusCode status = HttpStatusCode.Created)
    { using var r = await s.SendAsync(HttpMethod.Post, path, body); return await Body<FinancialWriteResponse>(r, status); }
    private static async Task Error(BrowserSession s, string path, object body, string code, HttpStatusCode status = HttpStatusCode.Conflict)
    { using var r = await s.SendAsync(HttpMethod.Post, path, body); var json = await Body<JsonElement>(r, status); Assert.Equal(code, json.GetProperty("code").GetString()); }
    private async Task<ServiceResponse> Service(BrowserSession s, int offset = 0, bool confirmed = true)
    {
        var r = new ServiceRequest(customer, TripType.OneWay, 2, 100, Currency.DOP, [new(LegType.Outbound, "Origen prueba", "Destino prueba", Time.AddHours(offset), Time.AddHours(offset + 1), driver, vehicle)]);
        using var created = await s.SendAsync(HttpMethod.Post, "/api/services", r); var service = await Body<ServiceResponse>(created, HttpStatusCode.Created);
        if (!confirmed) return service;
        using var response = await s.SendAsync(HttpMethod.Post, $"/api/services/{service.Id}/confirm", new ConfirmServiceRequest(service.RowVersion, new DateOnly(2020, 1, 1)));
        return await Body<ServiceResponse>(response);
    }
    private static async Task<AccountResponse> Account(BrowserSession s, bool ar, Guid id) => (await s.Client.GetFromJsonAsync<AccountResponse>($"/api/accounts-{(ar ? "receivable" : "payable")}/{id}"))!;
    private async Task<AccountResponse> Payable(BrowserSession s, Guid? serviceId = null) => (await Post(s, "/api/accounts-payable", new PayableRequest("Acreedor de prueba", "Obligación de prueba", 100, Currency.DOP, new DateOnly(2020, 1, 1), serviceId))).Account!;
    private CollectionRequest Collection(AccountResponse a, decimal amount) => new(amount, a.Currency, PaymentMethod.BankTransfer, Time, "Cobro de prueba", a.RowVersion);
    private PaymentRequest Payment(AccountResponse a, decimal amount) => new(amount, a.Currency, PaymentMethod.Card, Time, "Pago de prueba", a.RowVersion, category);
    private static string LedgerPath(bool ar, Guid id) => $"/api/accounts-{(ar ? "receivable" : "payable")}/{id}/{(ar ? "collections" : "payments")}";
    private object Settlement(bool ar, AccountResponse a, decimal amount) => ar ? Collection(a, amount) : Payment(a, amount);

    [SqlServerFact]
    public async Task Financial_queries_translate_and_execute_without_loading_full_ledgers()
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var repository = scope.ServiceProvider.GetRequiredService<IFinancialRepository>();
        foreach (var receivable in new[] { true, false })
        {
            Assert.Empty((await repository.AccountsAsync(receivable, new(), FinancialManagement.Today, default)).Items);
            Assert.Empty((await repository.MovementsAsync(receivable, new(), null, null, default)).Items);
        }
    }

    [SqlServerFact]
    public async Task Category_crud_activation_and_historical_expenses_use_existing_fields()
    {
        using var s = await Login(true);
        using var created = await s.SendAsync(HttpMethod.Post, "/api/expense-categories", new CategoryRequest("  Categoría nueva  "));
        var c = await Body<CategoryResponse>(created, HttpStatusCode.Created); Assert.Equal("Categoría nueva", c.Name);
        using var edited = await s.SendAsync(HttpMethod.Put, $"/api/expense-categories/{c.Id}", new CategoryRequest("Categoría editada")); Assert.Equal("Categoría editada", (await Body<CategoryResponse>(edited)).Name);
        var expense = (await Post(s, "/api/expenses", new ExpenseRequest(10, Currency.USD, PaymentMethod.Cash, Time, "Gasto prueba", c.Id))).Movement!;
        using var off = await s.SendAsync(HttpMethod.Patch, $"/api/expense-categories/{c.Id}/status", new CatalogStatusRequest { IsActive = false }); Assert.False((await Body<CategoryResponse>(off)).IsActive);
        await Error(s, "/api/expenses", new ExpenseRequest(10, Currency.USD, PaymentMethod.Cash, Time, "Prueba rechazada", c.Id), "inactive_category");
        var history = await s.Client.GetFromJsonAsync<MovementResponse>($"/api/expenses/{expense.Id}"); Assert.Equal(c.Id, history!.ExpenseCategoryId);
        var page = await s.Client.GetFromJsonAsync<FinancialPage<CategoryResponse>>("/api/expense-categories?search=editada&isActive=false&pageSize=1"); Assert.Equal(1, page!.TotalCount);
        using var on = await s.SendAsync(HttpMethod.Patch, $"/api/expense-categories/{c.Id}/status", new { isActive = true }); Assert.True((await Body<CategoryResponse>(on)).IsActive);
        using var delete = await s.SendAsync(HttpMethod.Delete, $"/api/expense-categories/{c.Id}"); Assert.Equal(HttpStatusCode.MethodNotAllowed, delete.StatusCode);
    }
    [SqlServerFact]
    public async Task Standalone_movements_are_immutable_voidable_and_never_duplicate_themselves()
    {
        using var s = await Login();
        foreach (var income in new[] { true, false })
        {
            var path = income ? "/api/incomes" : "/api/expenses";
            object request = income ? new IncomeRequest(12.34m, Currency.USD, PaymentMethod.Other, Time, "Movimiento de prueba") : new ExpenseRequest(12.34m, Currency.USD, PaymentMethod.Other, Time, "Movimiento de prueba", category);
            var movement = (await Post(s, path, request)).Movement!; Assert.Null(movement.AccountId); Assert.Null(movement.ResolvedServiceId);
            using var edit = await s.SendAsync(HttpMethod.Put, path + "/" + movement.Id, request); Assert.Equal(HttpStatusCode.MethodNotAllowed, edit.StatusCode);
            var result = await Post(s, path + "/" + movement.Id + "/void", new VoidFinancialRequest(movement.RowVersion, "Corrección de prueba"), HttpStatusCode.OK);
            Assert.True(result.Movement!.IsVoided); Assert.NotEqual(movement.RowVersion, result.Movement.RowVersion); Assert.NotNull(result.Movement.VoidedByUserId);
            var repeat = await Post(s, path + "/" + movement.Id + "/void", new VoidFinancialRequest(movement.RowVersion, "Reintento de prueba"), HttpStatusCode.OK); Assert.Equal(result.Movement.RowVersion, repeat.Movement!.RowVersion);
            await using var db = database.CreateContext(); Assert.Equal(1, await db.AuditLogs.CountAsync(x => x.EntityId == movement.Id && x.EventType == "FinancialVoided"));
        }
        await using var check = database.CreateContext(); Assert.Equal(1, await check.IncomeTransactions.CountAsync()); Assert.Equal(1, await check.ExpenseTransactions.CountAsync());
    }
    [SqlServerFact]
    public async Task Collections_and_payments_derive_balances_restore_on_void_and_keep_canonical_associations()
    {
        using var s = await Login();
        foreach (var ar in new[] { true, false })
        {
            var service = ar ? await Service(s) : null;
            var account = ar ? await Account(s, true, service!.AccountReceivableId!.Value) : await Payable(s);
            Assert.Equal(FinancialStatus.Pending, account.Status); Assert.True(account.IsOverdue);
            var first = await Post(s, LedgerPath(ar, account.Id), Settlement(ar, account, 40)); var a = first.Account!;
            Assert.Equal(40, a.TotalPaid); Assert.Equal(60, a.OutstandingBalance); Assert.Equal(FinancialStatus.PartiallyPaid, a.Status); Assert.NotEqual(account.RowVersion, a.RowVersion);
            Assert.Null(first.Movement!.DirectServiceId); Assert.Equal(account.Id, first.Movement.AccountId); Assert.Equal(service?.Id, first.Movement.ResolvedServiceId);
            var wrongCurrency = ar ? (Collection(a, 1) with { Currency = Currency.USD }) : (CollectionRequest)(Payment(a, 1) with { Currency = Currency.USD });
            await Error(s, LedgerPath(ar, a.Id), wrongCurrency, "currency_mismatch");
            await Error(s, LedgerPath(ar, a.Id), Settlement(ar, a, 61), "overpayment");
            await Error(s, LedgerPath(ar, a.Id), Settlement(ar, account, 1), "financial_concurrency_conflict");
            var last = await Post(s, LedgerPath(ar, a.Id), Settlement(ar, a, 60)); Assert.Equal(FinancialStatus.Paid, last.Account!.Status); Assert.False(last.Account.IsOverdue); Assert.Equal(0, last.Account.OutstandingBalance);
            var list = await s.Client.GetFromJsonAsync<FinancialPage<MovementResponse>>($"/api/{(ar ? "incomes" : "expenses")}?accountId={a.Id}"); Assert.Equal(2, list!.TotalCount); Assert.Equal(100, list.Items.Sum(x => x.Amount));
            var restored = await Post(s, $"/api/{(ar ? "incomes" : "expenses")}/{first.Movement.Id}/void", new VoidFinancialRequest(first.Movement.RowVersion, "Anulación de abono prueba"), HttpStatusCode.OK);
            Assert.Equal(40, restored.Account!.OutstandingBalance); Assert.Equal(60, restored.Account.TotalPaid); Assert.Equal(FinancialStatus.PartiallyPaid, restored.Account.Status);
            var filtered = await s.Client.GetFromJsonAsync<FinancialPage<AccountResponse>>($"/api/accounts-{(ar ? "receivable" : "payable")}?status=2&overdue=true&currency=1"); Assert.Contains(filtered!.Items, x => x.Id == a.Id);
        }
        await using var db = database.CreateContext(); Assert.Equal(2, await db.IncomeTransactions.CountAsync()); Assert.Equal(2, await db.ExpenseTransactions.CountAsync());
    }
    [SqlServerFact]
    public async Task Obligations_do_not_create_expenses_and_voiding_requires_no_active_payments()
    {
        using var s = await Login(); var a = await Payable(s);
        await using (var db = database.CreateContext()) Assert.Empty(await db.ExpenseTransactions.ToListAsync());
        var payment = await Post(s, LedgerPath(false, a.Id), Payment(a, 100));
        await Error(s, $"/api/accounts-payable/{a.Id}/void", new VoidFinancialRequest(payment.Account!.RowVersion, "Anulación de prueba"), "active_movements");
        var restored = await Post(s, $"/api/expenses/{payment.Movement!.Id}/void", new VoidFinancialRequest(payment.Movement.RowVersion, "Corrección de prueba"), HttpStatusCode.OK);
        var result = await Post(s, $"/api/accounts-payable/{a.Id}/void", new VoidFinancialRequest(restored.Account!.RowVersion, "Obligación anulada de prueba"), HttpStatusCode.OK);
        Assert.Equal(FinancialStatus.Voided, result.Account!.Status); Assert.False(result.Account.IsOverdue);
        await Error(s, LedgerPath(false, a.Id), Payment(result.Account, 1), "voided_account");
    }
    [SqlServerFact]
    public async Task Inactive_or_missing_category_and_missing_accounts_do_not_change_a_payment_ledger()
    {
        using var s = await Login(); var account = await Payable(s);
        using var off = await s.SendAsync(HttpMethod.Patch, $"/api/expense-categories/{category}/status", new { isActive = false }); Assert.Equal(HttpStatusCode.OK, off.StatusCode);
        await Error(s, LedgerPath(false, account.Id), Payment(account, 1), "inactive_category");
        await Error(s, LedgerPath(false, account.Id), Payment(account, 1) with { ExpenseCategoryId = Guid.NewGuid() }, "inactive_category");
        await Error(s, LedgerPath(false, Guid.NewGuid()), Payment(account, 1), "account_not_found", HttpStatusCode.NotFound);
        var same = await Account(s, false, account.Id); Assert.Equal(account.RowVersion, same.RowVersion); Assert.Equal(0, same.TotalPaid);
        await using var db = database.CreateContext(); Assert.Empty(await db.ExpenseTransactions.ToListAsync());
    }
    [SqlServerFact]
    public async Task Service_associations_and_receivable_lifecycle_cannot_bypass_confirmation_or_cancellation()
    {
        using var s = await Login(); var pending = await Service(s, confirmed: false);
        await Error(s, "/api/incomes", new IncomeRequest(10, Currency.DOP, PaymentMethod.Cash, Time, "Anticipo prueba", pending.Id), "advance_requires_confirmation");
        var expense = await Post(s, "/api/expenses", new ExpenseRequest(10, Currency.DOP, PaymentMethod.Cash, Time, "Preparación de prueba", category, pending.Id)); Assert.Equal(pending.Id, expense.Movement!.DirectServiceId);
        var obligation = await Payable(s, pending.Id); Assert.Equal(pending.Id, obligation.TransportServiceId);
        using var blocked = await s.SendAsync(HttpMethod.Post, $"/api/services/{pending.Id}/cancel", new CancelServiceRequest(pending.RowVersion, "Prueba")); Assert.Equal(HttpStatusCode.Conflict, blocked.StatusCode);
        var confirmed = await Service(s, 3); var account = await Account(s, true, confirmed.AccountReceivableId!.Value);
        await Error(s, "/api/incomes", new IncomeRequest(10, Currency.DOP, PaymentMethod.Cash, Time, "Cobro directo ambiguo", confirmed.Id), "use_receivable");
        await Error(s, $"/api/accounts-receivable/{account.Id}/void", new VoidFinancialRequest(account.RowVersion, "Prueba"), "receivable_lifecycle");
        using var cancelled = await s.SendAsync(HttpMethod.Post, $"/api/services/{confirmed.Id}/cancel", new CancelServiceRequest(confirmed.RowVersion, "Cancelación prueba")); Assert.Equal(HttpStatusCode.OK, cancelled.StatusCode);
        var voided = await Account(s, true, account.Id); Assert.True(voided.IsVoided);
        var repeatedVoid = await Post(s, $"/api/accounts-receivable/{account.Id}/void", new VoidFinancialRequest(account.RowVersion, "Reintento de anulación de prueba"), HttpStatusCode.OK);
        Assert.Equal(voided.RowVersion, repeatedVoid.Account!.RowVersion);
        await Error(s, LedgerPath(true, account.Id), Collection(voided, 1), "voided_account");
        await Error(s, "/api/expenses", new ExpenseRequest(1, Currency.DOP, PaymentMethod.Cash, Time, "Prueba", category, confirmed.Id), "cancelled_service");
        await Error(s, "/api/accounts-payable", new PayableRequest("Prueba", "Prueba", 1, Currency.DOP, TransportServiceId: confirmed.Id), "cancelled_service");
        await Error(s, "/api/expenses", new ExpenseRequest(1, Currency.DOP, PaymentMethod.Cash, Time, "Prueba", category, Guid.NewGuid()), "service_not_found", HttpStatusCode.NotFound);
    }
    [SqlServerFact]
    public async Task Independent_sessions_cannot_overpay_concurrently_for_receivables_or_payables()
    {
        using var a = await Login(); using var b = await Login();
        foreach (var ar in new[] { true, false })
        {
            var service = ar ? await Service(a) : null;
            var account = ar ? await Account(a, true, service!.AccountReceivableId!.Value) : await Payable(a);
            var results = await Task.WhenAll(a.SendAsync(HttpMethod.Post, LedgerPath(ar, account.Id), Settlement(ar, account, 60)), b.SendAsync(HttpMethod.Post, LedgerPath(ar, account.Id), Settlement(ar, account, 60)));
            try { Assert.Single(results, r => r.StatusCode == HttpStatusCode.Created); Assert.Single(results, r => r.StatusCode == HttpStatusCode.Conflict); } finally { foreach (var r in results) r.Dispose(); }
            var actual = await Account(a, ar, account.Id); Assert.Equal(60, actual.TotalPaid); Assert.Equal(40, actual.OutstandingBalance);
            await Post(a, LedgerPath(ar, actual.Id), Settlement(ar, actual, 40));
            Assert.Equal(0, (await Account(a, ar, actual.Id)).OutstandingBalance);
        }
    }
    [SqlServerFact]
    public async Task Collection_racing_service_cancellation_preserves_all_or_nothing_integrity()
    {
        using var a = await Login(); using var b = await Login(); var service = await Service(a); var account = await Account(a, true, service.AccountReceivableId!.Value);
        var results = await Task.WhenAll(a.SendAsync(HttpMethod.Post, LedgerPath(true, account.Id), Collection(account, 100)), b.SendAsync(HttpMethod.Post, $"/api/services/{service.Id}/cancel", new CancelServiceRequest(service.RowVersion, "Carrera de prueba")));
        try { Assert.Single(results, r => r.IsSuccessStatusCode); Assert.Single(results, r => r.StatusCode == HttpStatusCode.Conflict); } finally { foreach (var r in results) r.Dispose(); }
        await using var db = database.CreateContext(); var current = await db.TransportServices.SingleAsync(); var ar = await db.AccountsReceivable.SingleAsync();
        if (current.Status == ServiceStatus.Cancelled) { Assert.True(ar.IsVoided); Assert.Empty(await db.IncomeTransactions.ToListAsync()); }
        else { Assert.Equal(ServiceStatus.Confirmed, current.Status); Assert.False(ar.IsVoided); Assert.Equal(100, await db.IncomeTransactions.SumAsync(x => x.Amount)); }
    }
    [SqlServerFact]
    public async Task Direct_expense_or_obligation_racing_cancellation_cannot_write_to_a_cancelled_service()
    {
        using var a = await Login(); using var b = await Login();
        foreach (var obligation in new[] { true, false })
        {
            var service = await Service(a, obligation ? 0 : 3, confirmed: false);
            object request = obligation ? new PayableRequest("Prueba", "Carrera obligación", 10, Currency.DOP, TransportServiceId: service.Id)
                : new ExpenseRequest(10, Currency.DOP, PaymentMethod.Cash, Time, "Carrera gasto", category, service.Id);
            var results = await Task.WhenAll(a.SendAsync(HttpMethod.Post, obligation ? "/api/accounts-payable" : "/api/expenses", request),
                b.SendAsync(HttpMethod.Post, $"/api/services/{service.Id}/cancel", new CancelServiceRequest(service.RowVersion, "Carrera prueba")));
            try { Assert.Single(results, r => r.IsSuccessStatusCode); Assert.Single(results, r => r.StatusCode == HttpStatusCode.Conflict); }
            finally { foreach (var r in results) r.Dispose(); }
            await using var db = database.CreateContext(); var current = await db.TransportServices.SingleAsync(x => x.Id == service.Id);
            var count = obligation ? await db.AccountsPayable.CountAsync(x => x.TransportServiceId == service.Id) : await db.ExpenseTransactions.CountAsync(x => x.TransportServiceId == service.Id);
            Assert.Equal(current.Status == ServiceStatus.Cancelled ? 0 : 1, count);
        }
    }
    [SqlServerFact]
    public async Task Account_void_racing_payment_and_movement_void_racing_collection_are_serialized()
    {
        using var a = await Login(); using var b = await Login(); var payable = await Payable(a);
        var results = await Task.WhenAll(a.SendAsync(HttpMethod.Post, LedgerPath(false, payable.Id), Payment(payable, 100)), b.SendAsync(HttpMethod.Post, $"/api/accounts-payable/{payable.Id}/void", new VoidFinancialRequest(payable.RowVersion, "Carrera prueba")));
        try { Assert.Single(results, r => r.IsSuccessStatusCode); Assert.Single(results, r => r.StatusCode == HttpStatusCode.Conflict); } finally { foreach (var r in results) r.Dispose(); }
        var actual = await Account(a, false, payable.Id); Assert.Equal(actual.IsVoided ? 0 : 100, actual.TotalPaid);
        var service = await Service(a); var ar = await Account(a, true, service.AccountReceivableId!.Value);
        var paid = await Post(a, LedgerPath(true, ar.Id), Collection(ar, 40));
        results = await Task.WhenAll(a.SendAsync(HttpMethod.Post, LedgerPath(true, ar.Id), Collection(paid.Account!, 40)), b.SendAsync(HttpMethod.Post, $"/api/incomes/{paid.Movement!.Id}/void", new VoidFinancialRequest(paid.Movement.RowVersion, "Corrección concurrente prueba")));
        try
        {
            Assert.Equal(HttpStatusCode.OK, results[1].StatusCode);
            Assert.Contains(results[0].StatusCode, new[] { HttpStatusCode.Created, HttpStatusCode.Conflict });
            var ledger = await Account(a, true, ar.Id); Assert.Equal(results[0].IsSuccessStatusCode ? 40 : 0, ledger.TotalPaid); Assert.InRange(ledger.OutstandingBalance, 0, ledger.OriginalAmount);
        }
        finally { foreach (var r in results) r.Dispose(); }
    }
    [SqlServerFact]
    public async Task Category_deactivation_races_expense_creation_without_losing_history()
    {
        using var a = await Login(); using var b = await Login();
        var results = await Task.WhenAll(a.SendAsync(HttpMethod.Post, "/api/expenses", new ExpenseRequest(1, Currency.DOP, PaymentMethod.Cash, Time, "Carrera prueba", category)), b.SendAsync(HttpMethod.Patch, $"/api/expense-categories/{category}/status", new { isActive = false }));
        try { Assert.Equal(HttpStatusCode.OK, results[1].StatusCode); Assert.Contains(results[0].StatusCode, new[] { HttpStatusCode.Created, HttpStatusCode.Conflict }); }
        finally { foreach (var r in results) r.Dispose(); }
        await Error(a, "/api/expenses", new ExpenseRequest(1, Currency.DOP, PaymentMethod.Cash, Time, "Después de desactivar prueba", category), "inactive_category");
        await using var db = database.CreateContext(); Assert.False((await db.ExpenseCategories.SingleAsync()).IsActive); Assert.InRange(await db.ExpenseTransactions.CountAsync(), 0, 1);
    }
    [SqlServerFact]
    public async Task Audit_or_movement_insert_failure_rolls_back_ledger_token_and_financial_effects()
    {
        using var s = await Login(); var service = await Service(s); var account = await Account(s, true, service.AccountReceivableId!.Value);
        foreach (var table in new[] { "AuditLogs", "IncomeTransactions" })
        {
            await using var db = database.CreateContext();
            var sql = table == "AuditLogs" ? "CREATE TRIGGER TestFinanceFailure ON AuditLogs AFTER INSERT AS BEGIN THROW 51090, 'Test failure', 1; END" : "CREATE TRIGGER TestFinanceFailure ON IncomeTransactions AFTER INSERT AS BEGIN THROW 51090, 'Test failure', 1; END";
            await db.Database.ExecuteSqlRawAsync(sql);
            try { using var response = await s.SendAsync(HttpMethod.Post, LedgerPath(true, account.Id), Collection(account, 50)); Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode); }
            finally { await db.Database.ExecuteSqlRawAsync("DROP TRIGGER TestFinanceFailure"); }
            var same = await Account(s, true, account.Id); Assert.Equal(account.RowVersion, same.RowVersion); Assert.Equal(0, same.TotalPaid);
            Assert.Empty(await db.IncomeTransactions.ToListAsync()); Assert.False(await db.AuditLogs.AnyAsync(x => x.EventType == "CollectionRecorded" || x.EventType == "AccountLedgerChanged"));
        }
        await Post(s, LedgerPath(true, account.Id), Collection(account, 50));
    }
    [SqlServerFact]
    public async Task Pagination_filters_histories_and_canonical_service_resolution_execute_in_sql()
    {
        using var s = await Login(); var service = await Service(s); var account = await Account(s, true, service.AccountReceivableId!.Value);
        await Post(s, LedgerPath(true, account.Id), Collection(account, 10));
        foreach (var income in new[] { true, false })
        {
            var path = income ? "/api/incomes" : "/api/expenses";
            for (var i = 0; i < 3; i++) await Post(s, path, income ? new IncomeRequest(10, Currency.USD, PaymentMethod.Other, Time.AddDays(i), "Filtro [%] prueba") : new ExpenseRequest(10, Currency.USD, PaymentMethod.Other, Time.AddDays(i), "Filtro [%] prueba", category, service.Id));
            var filtered = await s.Client.GetFromJsonAsync<FinancialPage<MovementResponse>>(path + $"?search=%5B%25%5D&currency=2&paymentMethod=4&isVoided=false&page=2&pageSize=1{(income ? "" : "&categoryId=" + category)}");
            Assert.Equal(3, filtered!.TotalCount); Assert.Single(filtered.Items); Assert.Equal(2, filtered.Page);
            var period = await s.Client.GetFromJsonAsync<FinancialPage<MovementResponse>>(path + "?currency=2&from=2031-01-02T14:00:00Z&to=2031-01-03T14:00:00Z"); Assert.Equal(1, period!.TotalCount);
            var resolved = await s.Client.GetFromJsonAsync<FinancialPage<MovementResponse>>(path + $"?serviceId={service.Id}"); Assert.Equal(income ? 1 : 3, resolved!.TotalCount);
        }
        var ars = await s.Client.GetFromJsonAsync<FinancialPage<AccountResponse>>("/api/accounts-receivable?search=Financiero&status=2&overdue=true&dueFrom=2020-01-01&dueTo=2020-01-01&pageSize=1"); Assert.Equal(1, ars!.TotalCount); Assert.Equal(90, ars.Items.Single().OutstandingBalance);
        var p = await Payable(s, service.Id); var aps = await s.Client.GetFromJsonAsync<FinancialPage<AccountResponse>>($"/api/accounts-payable?search=Acreedor&serviceId={service.Id}&status=1"); Assert.Equal(p.Id, aps!.Items.Single().Id);
    }
    [SqlServerFact]
    public async Task Authentication_roles_and_csrf_protect_all_financial_writers()
    {
        using var anonymous = factory.NewClient();
        foreach (var path in new[] { "expense-categories", "incomes", "expenses", "accounts-receivable", "accounts-payable" }) { using var response = await anonymous.GetAsync("/api/" + path); Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode); }
        using var staff = await Login(true); var service = await Service(staff); var account = await Account(staff, true, service.AccountReceivableId!.Value); var p = await Payable(staff);
        var income = await Post(staff, "/api/incomes", new IncomeRequest(1, Currency.DOP, PaymentMethod.Cash, Time, "Prueba")); var expense = await Post(staff, "/api/expenses", new ExpenseRequest(1, Currency.DOP, PaymentMethod.Cash, Time, "Prueba", category));
        foreach (var (path, version) in new[] { ($"/api/incomes/{income.Movement!.Id}/void", income.Movement.RowVersion), ($"/api/expenses/{expense.Movement!.Id}/void", expense.Movement.RowVersion), ($"/api/accounts-receivable/{account.Id}/void", account.RowVersion), ($"/api/accounts-payable/{p.Id}/void", p.RowVersion) })
            await Error(staff, path, new VoidFinancialRequest(version, "Prueba"), "http_403", HttpStatusCode.Forbidden);
        foreach (var (path, payload) in new (string, object)[] { ("/api/incomes", new IncomeRequest(1, Currency.DOP, PaymentMethod.Cash, Time, "Prueba")), ("/api/expenses", new ExpenseRequest(1, Currency.DOP, PaymentMethod.Cash, Time, "Prueba", category)), ("/api/accounts-payable", new PayableRequest("Prueba", "Prueba", 1, Currency.DOP)), (LedgerPath(true, account.Id), Collection(account, 1)), (LedgerPath(false, p.Id), Payment(p, 1)), ("/api/expense-categories", new CategoryRequest("Prueba")) })
        { using var response = await staff.SendAsync(HttpMethod.Post, path, payload, false); Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode); }
        await Post(staff, LedgerPath(true, account.Id), Collection(account, 1)); await Post(staff, LedgerPath(false, p.Id), Payment(p, 1));
    }
    [SqlServerFact]
    public async Task Invalid_money_offsets_unknown_fields_and_account_creation_are_rejected()
    {
        using var s = await Login();
        foreach (var invalid in new[] { new IncomeRequest(0, Currency.DOP, PaymentMethod.Cash, Time, "Prueba"), new IncomeRequest(1.001m, Currency.DOP, PaymentMethod.Cash, Time, "Prueba"), new IncomeRequest(1, (Currency)9, PaymentMethod.Cash, Time, "Prueba"), new IncomeRequest(1, Currency.DOP, (PaymentMethod)0, Time, "Prueba") })
            await Error(s, "/api/incomes", invalid, "validation_failed", HttpStatusCode.BadRequest);
        foreach (var unknown in new[] { new { amount = 1, currency = 1, paymentMethod = 1, occurredAt = "2031-01-01T10:00:00", description = "Prueba" },
            new { amount = 1, currency = 1, paymentMethod = 1, occurredAt = "2031-01-01T10:00:00Z", description = "Prueba", balance = 999 } as object,
            new { amount = 1, currency = 1, paymentMethod = 1, occurredAt = "2031-01-01T10:00:00Z", description = "Prueba", accountReceivableId = Guid.NewGuid() } })
        { using var response = await s.SendAsync(HttpMethod.Post, "/api/incomes", unknown); Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode); }
        using var manual = await s.SendAsync(HttpMethod.Post, "/api/accounts-receivable", new { amount = 100 }); Assert.Equal(HttpStatusCode.MethodNotAllowed, manual.StatusCode);
        foreach (var path in new[] { "/api/incomes?pageSize=101", "/api/expenses?paymentMethod=99", "/api/accounts-payable?status=99", "/api/accounts-receivable?dueFrom=2031-01-02&dueTo=2031-01-01" })
        { using var response = await s.Client.GetAsync(path); Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode); }
        await using var db = database.CreateContext(); Assert.Empty(await db.IncomeTransactions.ToListAsync());
    }
}
