using SurenosTours.Domain.Entities;
using SurenosTours.Domain.Enums;
using Xunit;

namespace SurenosTours.UnitTests;

public sealed class DomainModelTests
{
    private static readonly DateTimeOffset Departure = new(2026, 12, 10, 12, 0, 0, TimeSpan.Zero);

    private static TransportService Service(TripType type = TripType.OneWay, Currency currency = Currency.DOP) =>
        new(" ST-001 ", Guid.NewGuid(), type, 12, 1000m, currency,
            "Santo Domingo", "Punta Cana", Departure, Departure.AddHours(3));

    [Fact]
    public void Service_starts_with_one_outbound_leg_and_normalized_code()
    {
        var service = Service();
        Assert.Equal("ST-001", service.Code);
        Assert.Equal(ServiceStatus.Pending, service.Status);
        Assert.Equal(LegType.Outbound, Assert.Single(service.Legs).LegType);
        Assert.Equal(service.Id, service.Legs.Single().TransportServiceId);
        Assert.Null(service.Legs.Single().DriverId);
        Assert.Null(service.Legs.Single().VehicleId);
    }

    [Fact]
    public void Round_trip_is_one_service_with_at_most_two_unique_legs()
    {
        var service = Service(TripType.RoundTrip);
        var leg = service.AddLeg(LegType.Return, "Punta Cana", "Santo Domingo",
            Departure.AddDays(1), Departure.AddDays(1).AddHours(3));
        Assert.Equal(service.Id, leg.TransportServiceId);
        Assert.Equal(2, service.Legs.Count);
        Assert.Throws<InvalidOperationException>(() => service.AddLeg(LegType.Return, "A", "B",
            Departure.AddDays(2), Departure.AddDays(2).AddHours(1)));
    }

    [Theory]
    [InlineData(LegType.Outbound)]
    [InlineData(LegType.Return)]
    public void One_way_service_cannot_add_another_leg(LegType type)
    {
        Assert.Throws<InvalidOperationException>(() => Service().AddLeg(type, "A", "B", Departure, Departure.AddHours(1)));
    }

    [Fact]
    public void Round_trip_rejects_duplicate_outbound_before_reaching_capacity()
    {
        Assert.Throws<InvalidOperationException>(() => Service(TripType.RoundTrip).AddLeg(
            LegType.Outbound, "A", "B", Departure, Departure.AddHours(1)));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Passenger_and_vehicle_capacity_must_be_positive(int value)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new Vehicle("A123", "Minibus", value));
        Assert.Throws<ArgumentOutOfRangeException>(() => new TransportService("T1", Guid.NewGuid(),
            TripType.OneWay, value, 100, Currency.DOP, "A", "B", Departure, Departure.AddHours(1)));
    }

    [Theory]
    [InlineData("0")]
    [InlineData("-1")]
    [InlineData("0.001")]
    [InlineData("10000000000000000")]
    public void Money_requires_positive_amount_with_two_decimal_places(string value)
    {
        var amount = decimal.Parse(value, System.Globalization.CultureInfo.InvariantCulture);
        Assert.Throws<ArgumentOutOfRangeException>(() => new AccountPayable("Vendor", "Fuel", amount, Currency.DOP));
        Assert.Throws<ArgumentOutOfRangeException>(() => IncomeTransaction.Standalone(
            amount, Currency.USD, PaymentMethod.Cash, Departure, "Income"));
    }

    [Fact]
    public void Invalid_currency_and_payment_method_are_rejected()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new AccountPayable("Vendor", "Cost", 10, (Currency)99));
        Assert.Throws<ArgumentOutOfRangeException>(() => IncomeTransaction.Standalone(10, Currency.DOP,
            (PaymentMethod)99, Departure, "Income"));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Arrival_must_follow_departure(int hours)
    {
        Assert.Throws<ArgumentException>(() => new TransportService("T", Guid.NewGuid(), TripType.OneWay,
            1, 10, Currency.DOP, "A", "B", Departure, Departure.AddHours(hours)));
    }

    [Fact]
    public void Assignment_rejects_inactive_company_resources()
    {
        var leg = Service().Legs.Single();
        var driver = new Driver("Ana", "Perez", "809-555-0000", "L1");
        var vehicle = new Vehicle(" a123 ", "Minibus", 15);
        Assert.Equal("A123", vehicle.LicensePlate);
        leg.Assign(driver, vehicle);
        Assert.Equal(driver.Id, leg.DriverId);
        Assert.Equal(vehicle.Id, leg.VehicleId);
        driver.Deactivate();
        Assert.Throws<InvalidOperationException>(() => leg.Assign(driver, vehicle));
    }

    [Fact]
    public void Receivable_snapshots_the_single_service_price_and_currency()
    {
        var service = Service(TripType.RoundTrip, Currency.USD);
        var account = new AccountReceivable(service);
        Assert.Equal(service.Id, account.TransportServiceId);
        Assert.Equal(1000m, account.Amount);
        Assert.Equal(Currency.USD, account.Currency);
    }

    [Fact]
    public void Receivable_balance_uses_only_nonvoided_movements_and_retains_history()
    {
        var account = new AccountReceivable(Service());
        var payment = IncomeTransaction.ForAccount(account, 250m, PaymentMethod.Cash, Departure, "Advance");
        var voided = IncomeTransaction.ForAccount(account, 100m, PaymentMethod.BankTransfer, Departure, "Mistake");
        var actor = Guid.NewGuid();
        voided.Void("Duplicate entry", actor);

        Assert.Equal(750m, account.CalculateOutstandingBalance([payment, voided]));
        Assert.True(voided.IsVoided);
        Assert.Equal(actor, voided.VoidedByUserId);
        Assert.NotNull(voided.VoidedAt);
        Assert.Equal("Duplicate entry", voided.VoidReason);
        Assert.Equal(100m, voided.Amount);
        Assert.Equal(account.TransportServiceId, payment.ResolveTransportServiceId(account));
        Assert.Null(payment.TransportServiceId);
        Assert.Throws<InvalidOperationException>(() => voided.Void("Again"));
    }

    [Fact]
    public void Account_ledgers_reject_other_accounts_and_mixed_currencies()
    {
        var account = new AccountReceivable(Service());
        var other = new AccountReceivable(Service(currency: Currency.USD));
        var payment = IncomeTransaction.ForAccount(other, 100, PaymentMethod.Cash, Departure, "Payment");
        Assert.Throws<ArgumentException>(() => account.CalculateOutstandingBalance([payment]));
        Assert.Throws<ArgumentException>(() => payment.ResolveTransportServiceId(account));
        Assert.Throws<ArgumentException>(() => other.CalculateOutstandingBalance([payment, payment]));
    }

    [Fact]
    public void Payable_balance_and_scope_come_from_the_linked_account()
    {
        var account = new AccountPayable("Vendor", "Fuel", 500, Currency.USD, transportServiceId: Service().Id);
        var category = new ExpenseCategory("Fuel");
        var payment = ExpenseTransaction.ForAccount(account, 200, category.Id, PaymentMethod.Cash, Departure, "Partial payment");
        Assert.Equal(300m, account.CalculateOutstandingBalance([payment]));
        Assert.Equal(Currency.USD, payment.Currency);
        Assert.Equal(account.TransportServiceId, payment.ResolveTransportServiceId(account));
        Assert.Null(payment.TransportServiceId);
        payment.Void("Incorrect amount");
        Assert.Equal(500m, account.CalculateOutstandingBalance([payment]));
    }

    [Fact]
    public void Voided_accounts_reject_new_movements()
    {
        var receivable = new AccountReceivable(Service());
        var payable = new AccountPayable("Vendor", "Fuel", 50, Currency.DOP);
        receivable.Void("Cancelled");
        payable.Void("Cancelled");
        Assert.Throws<InvalidOperationException>(() =>
            IncomeTransaction.ForAccount(receivable, 10, PaymentMethod.Cash, Departure, "Payment"));
        Assert.Throws<InvalidOperationException>(() =>
            ExpenseTransaction.ForAccount(payable, 10, Guid.NewGuid(), PaymentMethod.Cash, Departure, "Payment"));
    }

    [Fact]
    public void Standalone_movements_can_be_independent_or_directly_linked_to_a_service()
    {
        var category = new ExpenseCategory("Office");
        var income = IncomeTransaction.Standalone(10, Currency.USD, PaymentMethod.Cash, Departure, "Other income");
        var serviceId = Service().Id;
        var expense = ExpenseTransaction.Standalone(20, Currency.DOP, category.Id,
            PaymentMethod.BankTransfer, Departure, "Service expense", serviceId);
        Assert.Null(income.AccountReceivableId);
        Assert.Null(income.ResolveTransportServiceId());
        Assert.Null(expense.AccountPayableId);
        Assert.Equal(serviceId, expense.ResolveTransportServiceId());
    }

    [Fact]
    public void Required_text_ids_and_void_reasons_are_validated_without_partial_changes()
    {
        Assert.Throws<ArgumentException>(() => new Customer(" ", "Perez", "809"));
        Assert.Throws<ArgumentException>(() => new ExpenseCategory(new string('a', 101)));
        Assert.Throws<ArgumentException>(() => new AuditLog("Change", "Customer", Guid.Empty, "Summary"));
        var payment = IncomeTransaction.Standalone(10, Currency.DOP, PaymentMethod.Cash, Departure, "Income");
        Assert.Throws<ArgumentException>(() => payment.Void(" "));
        Assert.False(payment.IsVoided);
        Assert.Null(payment.VoidedAt);
        Assert.Throws<ArgumentException>(() => payment.Void("Reason", Guid.Empty));
        Assert.False(payment.IsVoided);
    }

    [Fact]
    public void Domain_has_no_EF_or_Identity_dependencies()
    {
        var dependencies = typeof(Customer).Assembly.GetReferencedAssemblies();
        Assert.DoesNotContain(dependencies, x =>
            x.Name!.Contains("EntityFramework") || x.Name.Contains("Identity") || x.Name.Contains("Infrastructure"));
    }
}
