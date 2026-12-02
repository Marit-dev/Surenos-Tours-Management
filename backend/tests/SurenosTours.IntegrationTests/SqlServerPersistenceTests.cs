using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using SurenosTours.Domain.Entities;
using SurenosTours.Domain.Enums;
using SurenosTours.Infrastructure.Identity;
using SurenosTours.Infrastructure.Persistence;
using Xunit;

namespace SurenosTours.IntegrationTests;

public sealed class SqlServerPersistenceTests(SqlServerDatabaseFixture database) : IClassFixture<SqlServerDatabaseFixture>
{
    private static readonly DateTimeOffset Departure = new(2026, 12, 10, 12, 0, 0, TimeSpan.Zero);
    private static string Code() => Guid.NewGuid().ToString("N")[..20].ToUpperInvariant();

    private static TransportService NewService(Customer customer, TripType tripType = TripType.OneWay) =>
        new(Code(), customer.Id, tripType, 5, 1000, Currency.DOP, "Santo Domingo", "Punta Cana", Departure, Departure.AddHours(3));

    private static async Task<(Customer Customer, TransportService Service)> SeedService(ApplicationDbContext context)
    {
        var customer = new Customer("Ana", "Perez", "809-555-0000");
        var service = NewService(customer);
        context.AddRange(customer, service);
        await context.SaveChangesAsync();
        return (customer, service);
    }

    private static async Task AssertConstraint(Func<Task> action, params int[] allowedNumbers)
    {
        var exception = await Assert.ThrowsAnyAsync<Exception>(action);
        var sql = exception as SqlException ?? exception.InnerException as SqlException;
        Assert.NotNull(sql);
        Assert.Contains(sql.Number, allowedNumbers);
    }

    [SqlServerFact]
    public async Task Initial_migration_creates_real_relational_tables_and_matches_current_model()
    {
        await using var context = database.CreateContext();
        var migrations = await context.Database.GetAppliedMigrationsAsync();
        Assert.Equal(2, migrations.Count());
        Assert.Empty(await context.Database.GetPendingMigrationsAsync());
        Assert.False(context.Database.HasPendingModelChanges());
        Assert.True(await context.Database.CanConnectAsync());
    }

    [SqlServerFact]
    public async Task Database_enforces_one_receivable_per_service()
    {
        await using var context = database.CreateContext();
        var (_, service) = await SeedService(context);
        context.Add(new AccountReceivable(service));
        await context.SaveChangesAsync();
        context.ChangeTracker.Clear();
        context.Add(new AccountReceivable(service));
        await AssertConstraint(() => context.SaveChangesAsync(), 2601, 2627);
    }

    [SqlServerFact]
    public async Task Database_enforces_unique_leg_types_and_at_most_two_types()
    {
        await using var context = database.CreateContext();
        var (_, service) = await SeedService(context);
        var legId = service.Legs.Single().Id;
        await AssertConstraint(() => context.Database.ExecuteSqlInterpolatedAsync($@"
            INSERT INTO ServiceLegs (Id, TransportServiceId, LegType, Origin, Destination, DepartureAt, ArrivalAt, Status)
            SELECT NEWID(), TransportServiceId, LegType, Origin, Destination, DepartureAt, ArrivalAt, Status
            FROM ServiceLegs WHERE Id = {legId}"), 2601, 2627);
        await AssertConstraint(() => context.Database.ExecuteSqlInterpolatedAsync(
            $"UPDATE ServiceLegs SET LegType = 'Third' WHERE Id = {legId}"), 547);
    }

    [SqlServerFact]
    public async Task Database_enforces_service_codes_and_vehicle_plates()
    {
        await using var context = database.CreateContext();
        var (customer, service) = await SeedService(context);
        var other = NewService(customer);
        context.Add(other);
        await context.SaveChangesAsync();
        await AssertConstraint(() => context.Database.ExecuteSqlInterpolatedAsync(
            $"UPDATE TransportServices SET Code = {service.Code} WHERE Id = {other.Id}"), 2601, 2627);
        var vehicle = new Vehicle(Code(), "Minibus", 10);
        context.Add(vehicle);
        await context.SaveChangesAsync();
        context.Add(new Vehicle(vehicle.LicensePlate, "Other", 12));
        await AssertConstraint(() => context.SaveChangesAsync(), 2601, 2627);
    }

    [SqlServerFact]
    public async Task Database_enforces_positive_money_currency_capacity_passengers_and_schedule()
    {
        await using var context = database.CreateContext();
        var (_, service) = await SeedService(context);
        var income = IncomeTransaction.Standalone(10.25m, Currency.DOP, PaymentMethod.Cash, Departure, "Income");
        var vehicle = new Vehicle(Code(), "Minibus", 10);
        context.AddRange(income, vehicle);
        await context.SaveChangesAsync();
        await AssertConstraint(() => context.Database.ExecuteSqlInterpolatedAsync(
            $"UPDATE IncomeTransactions SET Amount = 0 WHERE Id = {income.Id}"), 547);
        await AssertConstraint(() => context.Database.ExecuteSqlInterpolatedAsync(
            $"UPDATE IncomeTransactions SET Currency = 'EUR' WHERE Id = {income.Id}"), 547);
        await AssertConstraint(() => context.Database.ExecuteSqlInterpolatedAsync(
            $"UPDATE TransportServices SET PassengerCount = 0 WHERE Id = {service.Id}"), 547);
        await AssertConstraint(() => context.Database.ExecuteSqlInterpolatedAsync(
            $"UPDATE Vehicles SET Capacity = 0 WHERE Id = {vehicle.Id}"), 547);
        var legId = service.Legs.Single().Id;
        await AssertConstraint(() => context.Database.ExecuteSqlInterpolatedAsync(
            $"UPDATE ServiceLegs SET ArrivalAt = DepartureAt WHERE Id = {legId}"), 547);
        Assert.Equal(10.25m, (await context.IncomeTransactions.AsNoTracking().SingleAsync(x => x.Id == income.Id)).Amount);
    }

    [SqlServerFact]
    public async Task Database_enforces_referential_integrity_and_does_not_cascade_customer_deletion()
    {
        await using var context = database.CreateContext();
        var (customer, service) = await SeedService(context);
        var legId = service.Legs.Single().Id;
        var missingId = Guid.NewGuid();
        await AssertConstraint(() => context.Database.ExecuteSqlInterpolatedAsync(
            $"UPDATE ServiceLegs SET DriverId = {missingId} WHERE Id = {legId}"), 547);
        await AssertConstraint(() => context.Database.ExecuteSqlInterpolatedAsync(
            $"DELETE FROM Customers WHERE Id = {customer.Id}"), 547);
        Assert.True(await context.TransportServices.AnyAsync(x => x.Id == service.Id));
    }

    [SqlServerFact]
    public async Task Receivable_payments_enforce_same_currency_and_no_redundant_service_reference()
    {
        await using var context = database.CreateContext();
        var (_, service) = await SeedService(context);
        var account = new AccountReceivable(service);
        var payment = IncomeTransaction.ForAccount(account, 100, PaymentMethod.Cash, Departure, "Advance");
        context.AddRange(account, payment);
        await context.SaveChangesAsync();
        await AssertConstraint(() => context.Database.ExecuteSqlInterpolatedAsync(
            $"UPDATE IncomeTransactions SET Currency = 'USD' WHERE Id = {payment.Id}"), 547);
        await AssertConstraint(() => context.Database.ExecuteSqlInterpolatedAsync(
            $"UPDATE IncomeTransactions SET TransportServiceId = {service.Id} WHERE Id = {payment.Id}"), 547);
    }

    [SqlServerFact]
    public async Task Payable_payments_enforce_same_currency_and_support_accounts_without_service()
    {
        await using var context = database.CreateContext();
        var category = new ExpenseCategory("Office");
        var account = new AccountPayable("Vendor", "Office", 100, Currency.USD);
        var payment = ExpenseTransaction.ForAccount(account, 50, category.Id, PaymentMethod.BankTransfer, Departure, "Partial");
        context.AddRange(category, account, payment);
        await context.SaveChangesAsync();
        Assert.Null(account.TransportServiceId);
        await AssertConstraint(() => context.Database.ExecuteSqlInterpolatedAsync(
            $"UPDATE ExpenseTransactions SET Currency = 'DOP' WHERE Id = {payment.Id}"), 547);
        var (_, service) = await SeedService(context);
        await AssertConstraint(() => context.Database.ExecuteSqlInterpolatedAsync(
            $"UPDATE ExpenseTransactions SET TransportServiceId = {service.Id} WHERE Id = {payment.Id}"), 547);
        await AssertConstraint(() => context.Database.ExecuteSqlInterpolatedAsync(
            $"UPDATE ExpenseTransactions SET ExpenseCategoryId = {Guid.NewGuid()} WHERE Id = {payment.Id}"), 547);
    }

    [SqlServerFact]
    public async Task Rowversion_rejects_concurrent_financial_updates_and_keeps_voided_history()
    {
        Guid id;
        await using (var seed = database.CreateContext())
        {
            var payment = IncomeTransaction.Standalone(25, Currency.DOP, PaymentMethod.Cash, Departure, "Income");
            seed.Add(payment);
            await seed.SaveChangesAsync();
            id = payment.Id;
        }
        await using var first = database.CreateContext();
        await using var second = database.CreateContext();
        var a = await first.IncomeTransactions.SingleAsync(x => x.Id == id);
        var b = await second.IncomeTransactions.SingleAsync(x => x.Id == id);
        a.Void("Duplicate");
        b.Void("Incorrect");
        await first.SaveChangesAsync();
        await Assert.ThrowsAsync<DbUpdateConcurrencyException>(() => second.SaveChangesAsync());
        await using var verify = database.CreateContext();
        var persisted = await verify.IncomeTransactions.SingleAsync(x => x.Id == id);
        Assert.True(persisted.IsVoided);
        Assert.Equal("Duplicate", persisted.VoidReason);
        Assert.Equal(25m, persisted.Amount);
        Assert.NotEmpty(persisted.RowVersion);
    }

    [SqlServerFact]
    public async Task Audit_references_Identity_users_and_protects_history()
    {
        await using var context = database.CreateContext();
        var user = new ApplicationUser { Id = Guid.NewGuid(), UserName = Code(), DisplayName = "Administrator" };
        var customer = new Customer("Ana", "Perez", "809", actorId: user.Id);
        var log = new AuditLog("Create", "Customer", customer.Id, "Created customer", user.Id);
        context.AddRange(user, customer, log);
        await context.SaveChangesAsync();
        await AssertConstraint(() => context.Database.ExecuteSqlInterpolatedAsync(
            $"DELETE FROM AspNetUsers WHERE Id = {user.Id}"), 547);
        context.Remove(log);
        await Assert.ThrowsAsync<InvalidOperationException>(() => context.SaveChangesAsync());
    }

    [SqlServerFact]
    public async Task Confirmed_leg_requires_assignments_at_database_level()
    {
        await using var context = database.CreateContext();
        var (_, service) = await SeedService(context);
        var legId = service.Legs.Single().Id;
        await AssertConstraint(() => context.Database.ExecuteSqlInterpolatedAsync(
            $"UPDATE ServiceLegs SET Status = 'Confirmed' WHERE Id = {legId}"), 547);
    }

    [SqlServerFact]
    public async Task Database_enforces_unique_normalized_email_independently_of_Identity_validation()
    {
        await using var context = database.CreateContext();
        var email = Code() + "@EXAMPLE.TEST";
        context.Users.Add(new ApplicationUser { Id = Guid.NewGuid(), NormalizedEmail = email, DisplayName = "First" });
        await context.SaveChangesAsync();
        context.Users.Add(new ApplicationUser { Id = Guid.NewGuid(), NormalizedEmail = email, DisplayName = "Second" });
        await AssertConstraint(() => context.SaveChangesAsync(), 2601, 2627);
    }
}
