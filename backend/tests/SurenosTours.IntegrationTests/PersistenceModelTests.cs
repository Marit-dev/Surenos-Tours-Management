using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using SurenosTours.Domain.Common;
using SurenosTours.Domain.Entities;
using SurenosTours.Domain.Enums;
using SurenosTours.Infrastructure.Identity;
using SurenosTours.Infrastructure.Persistence;
using Xunit;

namespace SurenosTours.IntegrationTests;

// Metadata checks only: these do not claim that SQL constraints have executed.
public sealed class PersistenceModelTests
{
    private static ApplicationDbContext Context() => new(new DbContextOptionsBuilder<ApplicationDbContext>()
        .UseSqlServer("Server=localhost;Database=ModelMetadataOnly;Integrated Security=True;Encrypt=True").Options);

    [Fact]
    public void Model_has_eleven_domain_tables_and_seven_Identity_tables_without_shadow_foreign_keys()
    {
        using var context = Context();
        var model = context.GetService<IDesignTimeModel>().Model;
        Assert.Equal(18, model.GetEntityTypes().Count());
        Assert.Contains(model.GetEntityTypes(), x => x.ClrType == typeof(ApplicationUser));
        Assert.DoesNotContain(model.GetEntityTypes().SelectMany(x => x.GetForeignKeys()).SelectMany(x => x.Properties),
            x => x.IsShadowProperty());
        Assert.All(model.GetEntityTypes().SelectMany(x => x.GetForeignKeys()),
            x => Assert.Equal(DeleteBehavior.NoAction, x.DeleteBehavior));
    }

    [Fact]
    public void All_monetary_columns_have_decimal_18_2_precision_and_currency_checks()
    {
        using var context = Context();
        var model = context.GetService<IDesignTimeModel>().Model;
        var amounts = model.GetEntityTypes().SelectMany(x => x.GetProperties())
            .Where(x => x.ClrType == typeof(decimal)).ToArray();
        Assert.Equal(5, amounts.Length);
        Assert.All(amounts, x =>
        {
            Assert.Equal(18, x.GetPrecision());
            Assert.Equal(2, x.GetScale());
            Assert.Equal("decimal(18,2)", x.GetColumnType());
            Assert.Contains(((IEntityType)x.DeclaringType).GetCheckConstraints(), c => c.Sql.Contains("> 0"));
        });
        foreach (var type in model.GetEntityTypes().Where(x => x.FindProperty("Currency") is not null))
        {
            Assert.Equal(3, type.FindProperty("Currency")!.GetMaxLength());
            Assert.Contains(type.GetCheckConstraints(), x => x.Sql.Contains("'DOP', 'USD'"));
        }
    }

    [Fact]
    public void Receivable_is_unique_per_service_and_legs_have_a_unique_type_per_service()
    {
        using var context = Context();
        var receivable = context.Model.FindEntityType(typeof(AccountReceivable))!;
        Assert.Contains(receivable.GetIndexes(), x => x.IsUnique &&
            x.Properties.Select(p => p.Name).SequenceEqual(["TransportServiceId"]));
        var leg = context.Model.FindEntityType(typeof(ServiceLeg))!;
        Assert.Contains(leg.GetIndexes(), x => x.IsUnique &&
            x.Properties.Select(p => p.Name).SequenceEqual(["TransportServiceId", "LegType"]));
        Assert.Contains(context.Model.FindEntityType(typeof(Vehicle))!.GetIndexes(),
            x => x.IsUnique && x.Properties.Single().Name == "LicensePlate");
        Assert.Contains(context.Model.FindEntityType(typeof(TransportService))!.GetIndexes(),
            x => x.IsUnique && x.Properties.Single().Name == "Code");
    }

    [Fact]
    public void Financial_foreign_keys_enforce_account_currency_without_duplicating_service_scope()
    {
        using var context = Context();
        var model = context.GetService<IDesignTimeModel>().Model;
        foreach (var type in new[] { typeof(IncomeTransaction), typeof(ExpenseTransaction) })
        {
            var entity = model.FindEntityType(type)!;
            Assert.Contains(entity.GetForeignKeys(), fk =>
                fk.Properties.Count == 2 && fk.Properties.Last().Name == "Currency" &&
                fk.PrincipalKey.Properties.Select(x => x.Name).SequenceEqual(["Id", "Currency"]));
            Assert.Contains(entity.GetCheckConstraints(), c => c.Name!.EndsWith("_Association"));
            Assert.True(entity.FindProperty("TransportServiceId")!.IsNullable);
        }
        Assert.True(model.FindEntityType(typeof(AccountPayable))!.FindProperty("TransportServiceId")!.IsNullable);
        Assert.False(model.FindEntityType(typeof(AccountReceivable))!.FindProperty("TransportServiceId")!.IsNullable);
    }

    [Fact]
    public void Financial_records_and_service_use_database_generated_concurrency_tokens()
    {
        using var context = Context();
        var types = context.Model.GetEntityTypes().Where(x =>
            typeof(FinancialRecord).IsAssignableFrom(x.ClrType) || x.ClrType == typeof(TransportService)).ToArray();
        Assert.Equal(5, types.Length);
        Assert.All(types, x =>
        {
            var version = x.FindProperty("RowVersion")!;
            Assert.True(version.IsConcurrencyToken);
            Assert.Equal(ValueGenerated.OnAddOrUpdate, version.ValueGenerated);
            Assert.Equal("rowversion", version.GetColumnType());
        });
    }

    [Fact]
    public void Required_relationships_and_pending_assignments_are_configured()
    {
        using var context = Context();
        var leg = context.Model.FindEntityType(typeof(ServiceLeg))!;
        Assert.False(leg.FindProperty("TransportServiceId")!.IsNullable);
        Assert.True(leg.FindProperty("DriverId")!.IsNullable);
        Assert.True(leg.FindProperty("VehicleId")!.IsNullable);
        var expense = context.Model.FindEntityType(typeof(ExpenseTransaction))!;
        Assert.False(expense.FindProperty("ExpenseCategoryId")!.IsNullable);
        Assert.Contains(expense.GetForeignKeys(), x => x.PrincipalEntityType.ClrType == typeof(ExpenseCategory));
        Assert.Contains(context.Model.FindEntityType(typeof(Customer))!.GetForeignKeys(),
            x => x.Properties.Single().Name == "CreatedByUserId" && x.PrincipalEntityType.ClrType == typeof(ApplicationUser));
        Assert.Contains(context.Model.FindEntityType(typeof(AuditLog))!.GetForeignKeys(),
            x => x.PrincipalEntityType.ClrType == typeof(ApplicationUser));
    }

    [Fact]
    public async Task Context_blocks_physical_financial_deletes_and_audit_edits_before_sending_SQL()
    {
        await using var context = Context();
        var income = IncomeTransaction.Standalone(10, Currency.DOP, PaymentMethod.Cash, DateTimeOffset.UtcNow, "Income");
        context.Attach(income);
        context.Remove(income);
        await Assert.ThrowsAsync<InvalidOperationException>(() => context.SaveChangesAsync());
        context.ChangeTracker.Clear();
        var log = new AuditLog("Create", "Customer", Guid.NewGuid(), "Summary");
        context.Attach(log);
        context.Entry(log).Property(x => x.Description).CurrentValue = "Changed";
        await Assert.ThrowsAsync<InvalidOperationException>(() => context.SaveChangesAsync());
    }

    [Fact]
    public void Identity_uses_Guid_keys_and_has_no_business_seed_data()
    {
        using var context = Context();
        var model = context.GetService<IDesignTimeModel>().Model;
        Assert.Equal(typeof(Guid), model.FindEntityType(typeof(ApplicationUser))!.FindPrimaryKey()!.Properties.Single().ClrType);
        Assert.NotNull(model.FindEntityType(typeof(IdentityRole<Guid>)));
        Assert.All(model.GetEntityTypes(), x => Assert.Empty(x.GetSeedData()));
    }
}
