using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SurenosTours.Application.Security;
using SurenosTours.Domain.Entities;
using SurenosTours.Domain.Enums;
using SurenosTours.Infrastructure.Persistence;
using Xunit;

namespace SurenosTours.IntegrationTests;

public sealed class CatalogTests : IAsyncLifetime
{
    private readonly SqlServerDatabaseFixture _database = new();
    private AuthenticationTestFactory _factory = null!;
    private readonly string _password = Guid.NewGuid().ToString("N") + "!aA9";
    private Guid _actor;
    private static readonly string[] Resources = ["customers", "drivers", "vehicles"];
    private static string Key() => Guid.NewGuid().ToString("N")[..12];

    public async Task InitializeAsync()
    {
        if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("SURENOS_TEST_SQLSERVER"))) return;
        await _database.InitializeAsync();
        try
        {
            _factory = new AuthenticationTestFactory(_database.ConnectionString);
            await using var scope = _factory.Services.CreateAsyncScope();
            var result = await scope.ServiceProvider.GetRequiredService<ISecurityInitializer>().BootstrapAdministratorAsync(
                new BootstrapAdministratorRequest { Email = "catalog-admin@example.test", DisplayName = "Catalog test", Password = _password }, default);
            Assert.True(result.Succeeded);
            _actor = result.Value!.UserId!.Value;
        }
        catch { await DisposeAsync(); throw; }
    }

    public async Task DisposeAsync()
    {
        if (_factory is not null) await _factory.DisposeAsync();
        await _database.DisposeAsync();
    }

    private async Task<BrowserSession> LoginAsync(bool administrative = false)
    {
        var session = new BrowserSession(_factory);
        using var login = await session.LoginAsync("catalog-admin@example.test", _password);
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        if (!administrative) return session;
        var password = Guid.NewGuid().ToString("N") + "!aA9";
        var email = Key() + "@example.test";
        using var create = await session.SendAsync(HttpMethod.Post, "/api/users", new CreateUserRequest
        { Email = email, DisplayName = "Catalog employee test", Password = password, Role = SecurityRoles.Administrative });
        Assert.Equal(HttpStatusCode.Created, create.StatusCode);
        session.Dispose();
        var employee = new BrowserSession(_factory);
        using var employeeLogin = await employee.LoginAsync(email, password);
        Assert.Equal(HttpStatusCode.OK, employeeLogin.StatusCode);
        return employee;
    }

    private static Dictionary<string, object?> Payload(string resource, string key) => resource switch
    {
        "customers" => new() { ["firstName"] = key, ["lastName"] = "Prueba", ["phone"] = "000-" + key, ["email"] = key + "@example.test" },
        "drivers" => new() { ["firstName"] = key, ["lastName"] = "Prueba", ["phone"] = "000-" + key, ["licenseNumber"] = key },
        _ => new() { ["licensePlate"] = key, ["description"] = "Prueba " + key, ["capacity"] = 5 }
    };

    private static async Task<JsonElement> CreateAsync(BrowserSession session, string resource, Dictionary<string, object?>? payload = null)
    {
        using var response = await session.SendAsync(HttpMethod.Post, "/api/" + resource, payload ?? Payload(resource, Key()));
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var value = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.EndsWith(value.GetProperty("id").GetString(), response.Headers.Location!.ToString());
        return value;
    }

    [SqlServerFact]
    public async Task Both_roles_can_create_read_update_deactivate_and_reactivate_all_catalogs_with_audit()
    {
        foreach (var administrative in new[] { false, true })
        {
            using var session = await LoginAsync(administrative);
            foreach (var resource in Resources)
            {
                var entity = await CreateAsync(session, resource);
                var id = entity.GetProperty("id").GetGuid();
                var route = $"/api/{resource}/{id}";
                using var get = await session.Client.GetAsync(route);
                Assert.Equal(HttpStatusCode.OK, get.StatusCode);
                using var update = await session.SendAsync(HttpMethod.Put, route, Payload(resource, Key()));
                Assert.Equal(HttpStatusCode.OK, update.StatusCode);
                foreach (var active in new[] { false, true })
                {
                    using var status = await session.SendAsync(HttpMethod.Patch, route + "/status", new { isActive = active });
                    Assert.Equal(HttpStatusCode.OK, status.StatusCode);
                    Assert.Equal(active, (await status.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("isActive").GetBoolean());
                }
                await using var db = _database.CreateContext();
                var audits = await db.AuditLogs.Where(x => x.EntityId == id).ToListAsync();
                Assert.Equal(4, audits.Count);
                Assert.All(audits, a => { Assert.NotNull(a.ActorUserId); Assert.Equal("Operación de catálogo administrativo.", a.Description); });
                Assert.Contains(audits, a => a.EventType.EndsWith("Created"));
                Assert.Contains(audits, a => a.EventType.EndsWith("Updated"));
                Assert.Contains(audits, a => a.EventType.EndsWith("Activated"));
                Assert.Contains(audits, a => a.EventType.EndsWith("Deactivated"));
                if (!administrative) Assert.All(audits, a => Assert.Equal(_actor, a.ActorUserId));
            }
        }
    }

    [SqlServerFact]
    public async Task Anonymous_access_and_mutations_without_csrf_are_denied_for_every_resource()
    {
        using var anonymous = new BrowserSession(_factory);
        using var administrator = await LoginAsync();
        foreach (var resource in Resources)
        {
            var id = (await CreateAsync(administrator, resource)).GetProperty("id").GetGuid();
            foreach (var (method, suffix, body) in new (HttpMethod, string, object?)[]
            { (HttpMethod.Get, "", null), (HttpMethod.Get, $"/{id}", null), (HttpMethod.Post, "", Payload(resource, Key())),
              (HttpMethod.Put, $"/{id}", Payload(resource, Key())), (HttpMethod.Patch, $"/{id}/status", new { isActive = false }) })
            {
                using var denied = await anonymous.SendAsync(method, "/api/" + resource + suffix, body, csrf: false);
                Assert.Equal(HttpStatusCode.Unauthorized, denied.StatusCode);
                if (method == HttpMethod.Get) continue;
                using var csrf = await administrator.SendAsync(method, "/api/" + resource + suffix, body, csrf: false);
                Assert.Equal(HttpStatusCode.Forbidden, csrf.StatusCode);
            }
            using var delete = await administrator.SendAsync(HttpMethod.Delete, $"/api/{resource}/{id}");
            Assert.Equal(HttpStatusCode.MethodNotAllowed, delete.StatusCode);
        }
    }

    [SqlServerFact]
    public async Task Required_fields_lengths_status_and_missing_identifiers_return_controlled_errors()
    {
        using var session = await LoginAsync();
        foreach (var resource in Resources)
        {
            foreach (var field in Payload(resource, Key()).Keys)
            {
                if (field == "email") continue;
                foreach (var bad in new object?[] { null, field == "capacity" ? -1 : " ", field == "capacity" ? 0 : new string('x', 300) })
                {
                    var request = Payload(resource, Key()); request[field] = bad;
                    using var invalid = await session.SendAsync(HttpMethod.Post, "/api/" + resource, request);
                    Assert.Equal(HttpStatusCode.BadRequest, invalid.StatusCode);
                }
            }
            using var missing = await session.Client.GetAsync($"/api/{resource}/{Guid.NewGuid()}");
            Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
            using var put = await session.SendAsync(HttpMethod.Put, $"/api/{resource}/{Guid.NewGuid()}", Payload(resource, Key()));
            Assert.Equal(HttpStatusCode.NotFound, put.StatusCode);
            using var patch = await session.SendAsync(HttpMethod.Patch, $"/api/{resource}/{Guid.NewGuid()}/status", new { isActive = true });
            Assert.Equal(HttpStatusCode.NotFound, patch.StatusCode);
            using var absentStatus = await session.SendAsync(HttpMethod.Patch, $"/api/{resource}/{Guid.NewGuid()}/status", new { });
            Assert.Equal(HttpStatusCode.BadRequest, absentStatus.StatusCode);
            foreach (var query in new[] { "page=0", "pageSize=101", "page=100001", "isActive=invalid", "search=" + new string('a', 255) })
            {
                using var invalidQuery = await session.Client.GetAsync($"/api/{resource}?{query}");
                Assert.Equal(HttpStatusCode.BadRequest, invalidQuery.StatusCode);
            }
        }
    }

    [SqlServerFact]
    public async Task Customer_email_is_optional_and_contacts_and_driver_licenses_are_not_unique()
    {
        using var session = await LoginAsync();
        foreach (var email in new string?[] { null, "", " ", "catalog@example.test", "catalog@example.test" })
        {
            var payload = Payload("customers", "same"); payload["email"] = email;
            var created = await CreateAsync(session, "customers", payload);
            if (string.IsNullOrWhiteSpace(email)) Assert.Equal(JsonValueKind.Null, created.GetProperty("email").ValueKind);
        }
        foreach (var email in new[] { "invalid", new string('a', 254) + "@example.test" })
        {
            var payload = Payload("customers", Key()); payload["email"] = email;
            using var response = await session.SendAsync(HttpMethod.Post, "/api/customers", payload);
            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        }
        await CreateAsync(session, "drivers", Payload("drivers", "same"));
        await CreateAsync(session, "drivers", Payload("drivers", "same"));
    }

    [SqlServerFact]
    public async Task Searches_are_global_literal_and_count_filters_before_deterministic_pagination()
    {
        using var session = await LoginAsync();
        foreach (var resource in Resources)
        {
            var prefix = Key();
            var first = await CreateAsync(session, resource, Payload(resource, prefix + "A"));
            var second = await CreateAsync(session, resource, Payload(resource, prefix + "B"));
            using var deactivate = await session.SendAsync(HttpMethod.Patch, $"/api/{resource}/{second.GetProperty("id").GetGuid()}/status", new { isActive = false });
            Assert.Equal(HttpStatusCode.OK, deactivate.StatusCode);
            using var response = await session.Client.GetAsync($"/api/{resource}?search={prefix}&pageSize=1&page=2");
            var page = await response.Content.ReadFromJsonAsync<JsonElement>();
            Assert.Equal(2, page.GetProperty("totalCount").GetInt32());
            Assert.Equal(second.GetProperty("id").GetGuid(), page.GetProperty("items")[0].GetProperty("id").GetGuid());
            foreach (var active in new[] { true, false })
            {
                using var filtered = await session.Client.GetAsync($"/api/{resource}?search={prefix}&isActive={active.ToString().ToLowerInvariant()}");
                var result = await filtered.Content.ReadFromJsonAsync<JsonElement>();
                Assert.Equal(1, result.GetProperty("totalCount").GetInt32());
                Assert.Equal(active, result.GetProperty("items")[0].GetProperty("isActive").GetBoolean());
            }
            foreach (var literal in new[] { "%", "_", "[" })
            {
                using var none = await session.Client.GetAsync($"/api/{resource}?search={Uri.EscapeDataString(literal)}");
                var result = await none.Content.ReadFromJsonAsync<JsonElement>();
                Assert.Equal(0, result.GetProperty("totalCount").GetInt32());
                Assert.Empty(result.GetProperty("items").EnumerateArray());
            }
            foreach (var field in Payload(resource, prefix + "A").Where(x => x.Key != "capacity"))
            {
                using var byField = await session.Client.GetAsync($"/api/{resource}?search={Uri.EscapeDataString((string)field.Value!)}");
                Assert.Contains((await byField.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("items").EnumerateArray(), x => x.GetProperty("id").GetGuid() == first.GetProperty("id").GetGuid());
            }
        }
    }

    [SqlServerFact]
    public async Task Plate_normalization_duplicates_updates_and_concurrent_inserts_are_controlled_and_atomic()
    {
        using var first = await LoginAsync(); using var second = await LoginAsync();
        var plate = Key();
        var payload = Payload("vehicles", " " + plate.ToLowerInvariant() + " ");
        var created = await CreateAsync(first, "vehicles", payload);
        Assert.Equal(plate.ToUpperInvariant(), created.GetProperty("licensePlate").GetString());
        using var duplicate = await second.SendAsync(HttpMethod.Post, "/api/vehicles", Payload("vehicles", plate));
        Assert.Equal(HttpStatusCode.Conflict, duplicate.StatusCode);
        Assert.Equal("duplicate_license_plate", (await duplicate.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("code").GetString());
        var other = await CreateAsync(first, "vehicles");
        using var update = await first.SendAsync(HttpMethod.Put, $"/api/vehicles/{other.GetProperty("id").GetGuid()}", Payload("vehicles", plate));
        Assert.Equal(HttpStatusCode.Conflict, update.StatusCode);
        var concurrentPlate = Key();
        var responses = await Task.WhenAll(first.SendAsync(HttpMethod.Post, "/api/vehicles", Payload("vehicles", concurrentPlate)), second.SendAsync(HttpMethod.Post, "/api/vehicles", Payload("vehicles", concurrentPlate)));
        try { Assert.Single(responses, r => r.StatusCode == HttpStatusCode.Created); Assert.Single(responses, r => r.StatusCode == HttpStatusCode.Conflict); }
        finally { foreach (var response in responses) response.Dispose(); }
        await using var db = _database.CreateContext();
        Assert.Equal(3, await db.Vehicles.CountAsync());
        Assert.Equal(3, await db.AuditLogs.CountAsync(x => x.EntityType == "Vehicle"));
        Assert.Equal(other.GetProperty("licensePlate").GetString(), (await db.Vehicles.FindAsync(other.GetProperty("id").GetGuid()))!.LicensePlate);
    }

    [SqlServerFact]
    public async Task Audit_failure_rolls_back_the_entity_and_update_in_the_same_transaction()
    {
        using var session = await LoginAsync();
        var created = await CreateAsync(session, "customers");
        var id = created.GetProperty("id").GetGuid();
        await using var db = _database.CreateContext();
        await db.Database.ExecuteSqlRawAsync("CREATE TRIGGER CatalogAuditFailure ON AuditLogs AFTER INSERT AS BEGIN THROW 51090, 'Test failure', 1; END");
        try
        {
            using var failed = await session.SendAsync(HttpMethod.Post, "/api/customers", Payload("customers", Key()));
            Assert.Equal(HttpStatusCode.ServiceUnavailable, failed.StatusCode);
            using var update = await session.SendAsync(HttpMethod.Put, $"/api/customers/{id}", Payload("customers", "Changed"));
            Assert.Equal(HttpStatusCode.ServiceUnavailable, update.StatusCode);
            Assert.Equal(1, await db.Customers.CountAsync());
            Assert.Equal(created.GetProperty("firstName").GetString(), (await db.Customers.FindAsync(id))!.FirstName);
            Assert.Equal(1, await db.AuditLogs.CountAsync(x => x.EntityType == "Customer"));
        }
        finally { await db.Database.ExecuteSqlRawAsync("DROP TRIGGER CatalogAuditFailure"); }
    }

    [SqlServerFact]
    public async Task Open_operations_block_deactivation_while_completed_and_cancelled_history_is_preserved()
    {
        using var session = await LoginAsync();
        foreach (var (serviceStatus, legStatus) in new[]
        {
            (ServiceStatus.Pending, ServiceLegStatus.Pending),
            (ServiceStatus.Confirmed, ServiceLegStatus.Confirmed),
            (ServiceStatus.InProgress, ServiceLegStatus.InProgress),
            (ServiceStatus.Completed, ServiceLegStatus.Completed),
            (ServiceStatus.Cancelled, ServiceLegStatus.Pending),
            (ServiceStatus.Pending, ServiceLegStatus.Cancelled),
            (ServiceStatus.Completed, ServiceLegStatus.Pending)
        })
        {
            var customer = new Customer("Prueba", Key(), "000");
            var driver = new Driver("Prueba", Key(), "000", Key());
            var vehicle = new Vehicle(Key(), "Prueba", 5);
            var departure = DateTimeOffset.UtcNow.AddDays(1);
            var service = new TransportService(Key(), customer.Id, TripType.OneWay, 1, 100, Currency.DOP,
                "Origen de prueba", "Destino de prueba", departure, departure.AddHours(1));
            var leg = service.Legs.Single();
            leg.Assign(driver, vehicle);
            await using (var seed = _database.CreateContext())
            {
                seed.AddRange(customer, driver, vehicle, service);
                seed.Entry(service).Property(x => x.Status).CurrentValue = serviceStatus;
                seed.Entry(leg).Property(x => x.Status).CurrentValue = legStatus;
                await seed.SaveChangesAsync();
            }
            foreach (var (resource, id) in new[] { ("customers", customer.Id), ("drivers", driver.Id), ("vehicles", vehicle.Id) })
            {
                var blocked = resource == "customers"
                    ? serviceStatus is ServiceStatus.Pending or ServiceStatus.Confirmed or ServiceStatus.InProgress
                    : serviceStatus != ServiceStatus.Cancelled && legStatus is ServiceLegStatus.Pending or ServiceLegStatus.Confirmed or ServiceLegStatus.InProgress;
                using var deactivate = await session.SendAsync(HttpMethod.Patch, $"/api/{resource}/{id}/status", new { isActive = false });
                Assert.Equal(blocked ? HttpStatusCode.Conflict : HttpStatusCode.OK, deactivate.StatusCode);
                var json = await deactivate.Content.ReadFromJsonAsync<JsonElement>();
                if (blocked) Assert.Equal("catalog_in_use", json.GetProperty("code").GetString());
                await using (var verify = _database.CreateContext())
                {
                    Assert.Equal(blocked ? 0 : 1, await verify.AuditLogs.CountAsync(x => x.EntityId == id));
                    Assert.Equal(customer.Id, (await verify.TransportServices.FindAsync(service.Id))!.CustomerId);
                    var persisted = await verify.ServiceLegs.FindAsync(leg.Id);
                    Assert.Equal(driver.Id, persisted!.DriverId); Assert.Equal(vehicle.Id, persisted.VehicleId);
                }
                using var reactivate = await session.SendAsync(HttpMethod.Patch, $"/api/{resource}/{id}/status", new { isActive = true });
                Assert.Equal(HttpStatusCode.OK, reactivate.StatusCode);
            }
        }
    }

    [SqlServerFact]
    public async Task OpenApi_describes_all_catalog_routes_cookie_csrf_and_dtos()
    {
        using var client = _factory.NewClient();
        using var response = await client.GetAsync("/openapi/v1.json");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var document = await response.Content.ReadFromJsonAsync<JsonElement>();
        foreach (var resource in Resources)
        {
            var paths = document.GetProperty("paths");
            var path = paths.GetProperty("/api/" + resource);
            Assert.True(path.TryGetProperty("get", out _));
            var post = path.GetProperty("post");
            Assert.True(post.TryGetProperty("security", out _));
            Assert.Contains(post.GetProperty("parameters").EnumerateArray(), p => p.GetProperty("name").GetString() == "X-CSRF-TOKEN");
            Assert.True(paths.GetProperty($"/api/{resource}/{{id}}").TryGetProperty("put", out _));
            Assert.True(paths.GetProperty($"/api/{resource}/{{id}}/status").TryGetProperty("patch", out _));
        }
    }
}
