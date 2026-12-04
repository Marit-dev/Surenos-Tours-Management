using SurenosTours.Application.Administration;
using SurenosTours.Application.Security;
using SurenosTours.Domain.Entities;
using Xunit;

namespace SurenosTours.UnitTests;

public sealed class CatalogTests
{
    [Theory]
    [InlineData(0, 20)] [InlineData(100001, 20)] [InlineData(1, 0)] [InlineData(1, 101)]
    public void Pagination_is_bounded(int page, int size) => Assert.NotNull(new CatalogQuery(page, size).Validate());

    [Fact]
    public void Queries_and_optional_status_are_validated()
    {
        Assert.Null(new CatalogQuery(1, 100, "%_[]", false).Validate());
        Assert.NotNull(new CatalogQuery(Search: new string('a', 255)).Validate());
        Assert.NotNull(SecurityValidation.Validate(new CatalogStatusRequest()));
        Assert.Null(SecurityValidation.Validate(new CatalogStatusRequest { IsActive = false }));
    }

    [Fact]
    public void Requests_enforce_required_fields_limits_email_and_capacity()
    {
        Assert.NotNull(SecurityValidation.Validate(new CustomerRequest()));
        Assert.NotNull(SecurityValidation.Validate(new DriverRequest()));
        Assert.NotNull(SecurityValidation.Validate(new VehicleRequest()));
        var customer = new CustomerRequest { FirstName = "Prueba", LastName = "Catálogo", Phone = "000" };
        Assert.Null(SecurityValidation.Validate(customer));
        Assert.NotNull(SecurityValidation.Validate(customer with { FirstName = new string('a', 101) }));
        Assert.NotNull(SecurityValidation.Validate(customer with { LastName = new string('a', 101) }));
        Assert.NotNull(SecurityValidation.Validate(customer with { Phone = new string('a', 31) }));
        Assert.NotNull(SecurityValidation.Validate(customer with { Email = "invalid" }));
        Assert.NotNull(SecurityValidation.Validate(customer with { Email = new string('a', 250) + "@example.test" }));
        Assert.Null(SecurityValidation.Validate(customer with { Email = "catalog@example.test" }));
        Assert.NotNull(SecurityValidation.Validate(new DriverRequest { FirstName = "Prueba", LastName = "Catálogo", Phone = "000", LicenseNumber = new string('a', 51) }));
        var vehicle = new VehicleRequest { LicensePlate = "TEST", Description = "Prueba", Capacity = 1 };
        Assert.Null(SecurityValidation.Validate(vehicle));
        Assert.NotNull(SecurityValidation.Validate(vehicle with { Capacity = 0 }));
        Assert.NotNull(SecurityValidation.Validate(vehicle with { Capacity = -1 }));
        Assert.NotNull(SecurityValidation.Validate(vehicle with { LicensePlate = new string('a', 21) }));
        Assert.NotNull(SecurityValidation.Validate(vehicle with { Description = new string('a', 201) }));
    }

    [Fact]
    public void Domain_updates_and_reactivation_preserve_identity_and_creation_metadata()
    {
        var actor = Guid.NewGuid();
        var customer = new Customer("A", "B", "000", actorId: actor);
        var id = customer.Id;
        var created = customer.CreatedAt;
        customer.Deactivate(actor); customer.Update(" C ", "D", "111", null, actor); customer.Activate(actor);
        Assert.Equal(id, customer.Id); Assert.Equal(created, customer.CreatedAt);
        Assert.Equal(actor, customer.CreatedByUserId); Assert.Equal(actor, customer.UpdatedByUserId);
        Assert.NotNull(customer.UpdatedAt); Assert.Equal("C", customer.FirstName); Assert.True(customer.IsActive);
        var driver = new Driver("A", "B", "000", "L");
        driver.Deactivate(); driver.Update("C", "D", "111", "L2"); driver.Activate();
        Assert.True(driver.IsActive); Assert.Equal("L2", driver.LicenseNumber);
        var vehicle = new Vehicle(" test ", "Prueba", 1);
        vehicle.Deactivate(); vehicle.Update(" next ", "Actualizada", 2); vehicle.Activate();
        Assert.True(vehicle.IsActive); Assert.Equal("NEXT", vehicle.LicensePlate); Assert.Equal(2, vehicle.Capacity);
        Assert.Throws<ArgumentOutOfRangeException>(() => vehicle.Update("TEST", "Prueba", 0));
        Assert.Equal("NEXT", vehicle.LicensePlate);
        Assert.Equal("Actualizada", vehicle.Description);
    }

    [Fact]
    public void Responses_expose_only_approved_catalog_fields()
    {
        Assert.Equal(["Id", "FirstName", "LastName", "Phone", "Email", "IsActive"], typeof(CustomerResponse).GetProperties().Select(x => x.Name));
        Assert.Equal(["Id", "FirstName", "LastName", "Phone", "LicenseNumber", "IsActive"], typeof(DriverResponse).GetProperties().Select(x => x.Name));
        Assert.Equal(["Id", "LicensePlate", "Description", "Capacity", "IsActive"], typeof(VehicleResponse).GetProperties().Select(x => x.Name));
    }

    [Fact]
    public async Task Application_validates_before_persistence_normalizes_optional_email_and_propagates_conflicts()
    {
        var repository = new CustomerRepository();
        var service = new CustomerCatalog(repository);
        var actor = Guid.NewGuid();
        var invalid = await service.CreateAsync(new CustomerRequest(), actor, default);
        Assert.Equal("validation_failed", invalid.Failure!.Code);
        Assert.Equal(0, repository.Saves);
        var created = await service.CreateAsync(new CustomerRequest { FirstName = " Prueba ", LastName = " Catálogo ", Phone = " 000 ", Email = " " }, actor, default);
        Assert.True(created.Succeeded); Assert.Null(created.Value!.Email);
        Assert.Equal("Prueba", created.Value.FirstName); Assert.Equal(actor, repository.Saved!.CreatedByUserId);
        repository.Failure = new(SecurityError.Conflict, "catalog_in_use", "Operación abierta.");
        var blocked = await service.SetStatusAsync(created.Value.Id, new() { IsActive = false }, actor, default);
        Assert.Equal("catalog_in_use", blocked.Failure!.Code);
        var page = await service.ListAsync(new(Search: " test "), default);
        Assert.True(page.Succeeded); Assert.Equal("test", repository.Query!.Search);
        var missing = await service.GetAsync(Guid.NewGuid(), default);
        Assert.Equal("catalog_not_found", missing.Failure!.Code);
    }

    private sealed class CustomerRepository : ICatalogRepository<Customer>
    {
        public int Saves { get; private set; }
        public Customer? Saved { get; private set; }
        public CatalogQuery? Query { get; private set; }
        public SecurityFailure? Failure { get; set; }
        public Task<Customer?> GetAsync(Guid id, CancellationToken ct) => Task.FromResult(Saved?.Id == id ? Saved : null);
        public Task<CatalogPage<Customer>> ListAsync(CatalogQuery query, CancellationToken ct)
        { Query = query; return Task.FromResult(new CatalogPage<Customer>([], query.Page, query.PageSize, 0)); }
        public Task<SecurityFailure?> SaveAsync(Customer entity, bool creating, string action, Guid actorId, CancellationToken ct)
        { Saves++; Saved = entity; return Task.FromResult(Failure); }
    }
}
