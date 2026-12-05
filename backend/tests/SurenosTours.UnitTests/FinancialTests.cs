using SurenosTours.Application.Finance;
using SurenosTours.Domain.Entities;
using SurenosTours.Domain.Enums;
using Xunit;

namespace SurenosTours.UnitTests;

public sealed class FinancialTests
{
    [Theory]
    [InlineData("0", false)] [InlineData("-1", false)] [InlineData("0.001", false)]
    [InlineData("0.01", true)] [InlineData("9999999999999999.99", true)] [InlineData("10000000000000000", false)]
    public void Money_obeys_decimal_18_2(string text, bool valid) => Assert.Equal(valid, FinancialManagement.Money(decimal.Parse(text, System.Globalization.CultureInfo.InvariantCulture)));
    [Theory]
    [InlineData(false, 100, 0, FinancialStatus.Pending)] [InlineData(false, 100, 25, FinancialStatus.PartiallyPaid)]
    [InlineData(false, 100, 100, FinancialStatus.Paid)] [InlineData(true, 100, 0, FinancialStatus.Voided)]
    public void Financial_state_is_derived_not_operational(bool voided, decimal amount, decimal paid, FinancialStatus expected) => Assert.Equal(expected, FinancialManagement.Status(voided, amount, paid));
    [Fact]
    public void Movement_validation_rejects_missing_text_enum_precision_and_date()
    {
        var r = new MovementRequest(1, Currency.USD, PaymentMethod.Cash, DateTimeOffset.UtcNow, "Prueba");
        Assert.Null(FinancialManagement.ValidateMovement(r));
        foreach (var bad in new[] { r with { Amount = 1.001m }, r with { Currency = (Currency)8 }, r with { PaymentMethod = (PaymentMethod)0 },
            r with { Description = " " }, r with { Description = new string('x', 501) }, r with { OccurredAt = default } }) Assert.NotNull(FinancialManagement.ValidateMovement(bad));
    }
    [Fact]
    public void Category_changes_preserve_identity_and_history_and_validate_name()
    {
        var c = new ExpenseCategory("Prueba"); var id = c.Id;
        c.Deactivate(); c.Update("Otra prueba"); Assert.False(c.IsActive); c.Activate(); Assert.True(c.IsActive); Assert.Equal(id, c.Id);
        Assert.Throws<ArgumentException>(() => c.Update(" "));
    }
    [Fact]
    public void Voiding_a_payment_restores_derived_balance_without_another_expense()
    {
        var a = new AccountPayable("Acreedor prueba", "Descripción prueba", 100, Currency.DOP);
        var p = ExpenseTransaction.ForAccount(a, 40, Guid.NewGuid(), PaymentMethod.BankTransfer, DateTimeOffset.UtcNow, "Abono prueba");
        Assert.Equal(60, a.CalculateOutstandingBalance([p])); Assert.Null(p.TransportServiceId); Assert.Equal(a.Id, p.AccountPayableId);
        p.Void("Corrección prueba"); Assert.Equal(100, a.CalculateOutstandingBalance([p]));
        a.RecordLedgerChange(Guid.NewGuid()); Assert.NotNull(a.UpdatedAt); a.Void("Obligación anulada");
        Assert.Throws<InvalidOperationException>(() => a.RecordLedgerChange(Guid.NewGuid()));
    }
}
