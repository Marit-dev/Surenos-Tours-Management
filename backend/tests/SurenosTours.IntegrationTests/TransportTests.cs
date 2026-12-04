using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SurenosTours.Application.Security;
using SurenosTours.Application.Transport;
using SurenosTours.Domain.Entities;
using SurenosTours.Domain.Enums;
using SurenosTours.Infrastructure.Persistence;
using Xunit;

namespace SurenosTours.IntegrationTests;

public sealed class TransportTests : IAsyncLifetime
{
    private readonly SqlServerDatabaseFixture database = new();
    private AuthenticationTestFactory factory = null!;
    private readonly string password = Guid.NewGuid().ToString("N") + "!aA9";
    private Guid customer, driver, vehicle;
    private static readonly DateTimeOffset Time = DateTimeOffset.Parse("2031-01-01T10:00:00-04:00");
    public async Task InitializeAsync()
    {
        if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("SURENOS_TEST_SQLSERVER"))) return;
        await database.InitializeAsync();
        try
        {
            factory = new AuthenticationTestFactory(database.ConnectionString);
            await using var scope = factory.Services.CreateAsyncScope();
            var result = await scope.ServiceProvider.GetRequiredService<ISecurityInitializer>().BootstrapAdministratorAsync(new BootstrapAdministratorRequest { Email = "transport@example.test", DisplayName = "Prueba transporte", Password = password }, default);
            Assert.True(result.Succeeded);
            await using var db = database.CreateContext();
            var c = new Customer("Prueba", "Cliente", "000"); var d = new Driver("Prueba", "Conductor", "000", "TEST"); var v = new Vehicle("TEST", "Vehículo de prueba", 10);
            customer = c.Id; driver = d.Id; vehicle = v.Id; db.AddRange(c, d, v); await db.SaveChangesAsync();
        }
        catch { await DisposeAsync(); throw; }
    }
    public async Task DisposeAsync() { if (factory is not null) await factory.DisposeAsync(); await database.DisposeAsync(); }
    private async Task<BrowserSession> Login(bool employee = false)
    {
        var session = new BrowserSession(factory); using var login = await session.LoginAsync("transport@example.test", password); Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        if (!employee) return session;
        var email = Guid.NewGuid().ToString("N") + "@example.test"; var secret = Guid.NewGuid().ToString("N") + "!aA9";
        using var created = await session.SendAsync(HttpMethod.Post, "/api/users", new CreateUserRequest { Email = email, DisplayName = "Prueba Administrativo", Password = secret, Role = SecurityRoles.Administrative }); Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        session.Dispose(); var staff = new BrowserSession(factory); using var signed = await staff.LoginAsync(email, secret); Assert.Equal(HttpStatusCode.OK, signed.StatusCode); return staff;
    }
    private ServiceRequest Request(int hour = 0, bool round = false, bool assigned = true) => new(customer, round ? TripType.RoundTrip : TripType.OneWay, 2, 1250.50m, Currency.DOP,
        round ? [Leg(LegType.Outbound, hour, assigned), Leg(LegType.Return, hour + 2, assigned)] : [Leg(LegType.Outbound, hour, assigned)]);
    private LegRequest Leg(LegType type, int hour, bool assigned) => new(type, "Origen de prueba", "Destino de prueba", Time.AddHours(hour), Time.AddHours(hour + 1), assigned ? driver : null, assigned ? vehicle : null);
    private static async Task<ServiceResponse> Body(HttpResponseMessage response, HttpStatusCode expected = HttpStatusCode.OK)
    {
        Assert.Equal(expected, response.StatusCode); return (await response.Content.ReadFromJsonAsync<ServiceResponse>())!;
    }
    private async Task<ServiceResponse> Create(BrowserSession session, ServiceRequest? request = null)
    { using var response = await session.SendAsync(HttpMethod.Post, "/api/services", request ?? Request()); return await Body(response, HttpStatusCode.Created); }
    private static async Task<ServiceResponse> Operation(BrowserSession session, ServiceResponse service, string operation, object? request = null)
    { using var response = await session.SendAsync(HttpMethod.Post, $"/api/services/{service.Id}/{operation}", request ?? new VersionRequest(service.RowVersion)); return await Body(response); }

    [SqlServerFact]
    public async Task Both_roles_create_confirm_and_complete_oneway_and_roundtrip_with_a_single_receivable_and_no_income()
    {
        foreach (var staff in new[] { false, true })
        {
            using var session = await Login(staff);
            foreach (var round in new[] { false, true })
            {
                var s = await Create(session, Request(staff ? round ? 20 : 10 : round ? 4 : 0, round) with { Currency = round ? Currency.USD : Currency.DOP });
                s = await Operation(session, s, "confirm", new ConfirmServiceRequest(s.RowVersion, new DateOnly(2031, 1, 2)));
                Assert.Equal(ServiceStatus.Confirmed, s.Status); Assert.NotNull(s.AccountReceivableId);
                var token = s.RowVersion; s = await Operation(session, s, "confirm", new ConfirmServiceRequest(s.RowVersion)); Assert.Equal(token, s.RowVersion);
                foreach (var leg in s.Legs)
                {
                    s = await Operation(session, s, $"legs/{leg.Id}/start"); Assert.Equal(ServiceStatus.InProgress, s.Status);
                    s = await Operation(session, s, $"legs/{leg.Id}/complete");
                    Assert.Equal(leg.LegType == LegType.Return || !round ? ServiceStatus.Completed : ServiceStatus.InProgress, s.Status);
                }
                await using var db = database.CreateContext(); var account = await db.AccountsReceivable.SingleAsync(x => x.TransportServiceId == s.Id);
                Assert.Equal(s.AgreedAmount, account.Amount); Assert.Equal(s.Currency, account.Currency); Assert.Equal(new DateOnly(2031, 1, 2), account.DueDate);
                Assert.Empty(await db.IncomeTransactions.ToListAsync()); Assert.Equal(1, await db.AuditLogs.CountAsync(x => x.EntityId == account.Id && x.EventType == "AccountReceivableCreated"));
                Assert.Contains(await db.AuditLogs.Where(x => x.EntityId == s.Id).ToListAsync(), x => x.EventType == "TransportServiceCompleted");
            }
        }
    }
    [SqlServerFact]
    public async Task Invalid_itineraries_precision_offsets_and_resources_are_rejected_without_writes()
    {
        using var session = await Login(); var valid = Request();
        foreach (var request in new object[]
        {
            valid with { Legs = null }, valid with { Legs = [] }, valid with { Legs = [valid.Legs![0], valid.Legs[0]] },
            valid with { TripType = TripType.RoundTrip }, valid with { PassengerCount = 0 }, valid with { AgreedAmount = 1.001m }, valid with { Currency = (Currency)999 },
            valid with { CustomerId = Guid.NewGuid() }, valid with { Legs = [valid.Legs![0] with { DriverId = Guid.NewGuid() }] },
            valid with { Legs = [valid.Legs![0] with { VehicleId = Guid.NewGuid() }] }, valid with { PassengerCount = 11 },
            valid with { Legs = [valid.Legs![0] with { Origin = " " }] }, valid with { Legs = [valid.Legs![0] with { ArrivalAt = Time }] },
            Request(round:true) with { Legs = [Leg(LegType.Outbound,0,true), Leg(LegType.Return,0,true)] },
            new { customerId = customer, tripType = 1, passengerCount = 1, agreedAmount = 1, currency = 1, legs = new[] { new { legType = 1, origin = "A", destination = "B", departureAt = "2031-01-01T10:00:00", arrivalAt = "2031-01-01T11:00:00" } } }
        })
        {
            using var response = await session.SendAsync(HttpMethod.Post, "/api/services", request); Assert.Contains(response.StatusCode, new[] { HttpStatusCode.BadRequest, HttpStatusCode.Conflict });
        }
        await using var db = database.CreateContext(); Assert.Empty(await db.TransportServices.ToListAsync()); Assert.Empty(await db.AuditLogs.Where(x => x.EntityType == "TransportService").ToListAsync());
    }
    [SqlServerFact]
    public async Task Inactive_customer_driver_vehicle_and_capacity_are_revalidated_inside_mutations()
    {
        using var session = await Login();
        foreach (var (resource, id) in new[] { ("customers", customer), ("drivers", driver), ("vehicles", vehicle) })
        {
            using var off = await session.SendAsync(HttpMethod.Patch, $"/api/{resource}/{id}/status", new { isActive = false }); Assert.Equal(HttpStatusCode.OK, off.StatusCode);
            using var denied = await session.SendAsync(HttpMethod.Post, "/api/services", Request()); Assert.Equal(HttpStatusCode.Conflict, denied.StatusCode);
            using var on = await session.SendAsync(HttpMethod.Patch, $"/api/{resource}/{id}/status", new { isActive = true }); Assert.Equal(HttpStatusCode.OK, on.StatusCode);
        }
        var pending = await Create(session, Request(assigned:false)); using var confirm = await session.SendAsync(HttpMethod.Post, $"/api/services/{pending.Id}/confirm", new ConfirmServiceRequest(pending.RowVersion)); Assert.Equal(HttpStatusCode.Conflict, confirm.StatusCode);
        await using var db = database.CreateContext(); Assert.Empty(await db.AccountsReceivable.ToListAsync());
    }
    [SqlServerFact]
    public async Task Driver_and_vehicle_conflicts_adjacency_self_edit_and_availability_match_half_open_intervals()
    {
        using var session = await Login(); var s = await Create(session);
        Guid otherDriver, otherVehicle;
        await using (var db = database.CreateContext()) { var d = new Driver("Otro", "Prueba", "000", "TEST2"); var v = new Vehicle("TEST2", "Prueba", 10); otherDriver=d.Id; otherVehicle=v.Id; db.AddRange(d,v); await db.SaveChangesAsync(); }
        foreach (var leg in new[] { Leg(LegType.Outbound,0,true) with { VehicleId=otherVehicle }, Leg(LegType.Outbound,0,true) with { DriverId=otherDriver } })
        { using var denied = await session.SendAsync(HttpMethod.Post,"/api/services",Request() with { Legs=[leg] }); Assert.Equal(HttpStatusCode.Conflict,denied.StatusCode); }
        using var edited = await session.SendAsync(HttpMethod.Put,$"/api/services/{s.Id}",Request() with { RowVersion=s.RowVersion }); s=await Body(edited);
        await Create(session,Request(1));
        var query=$"/api/services/availability?departureAt={Uri.EscapeDataString(Time.ToString("O"))}&arrivalAt={Uri.EscapeDataString(Time.AddHours(1).ToString("O"))}&passengerCount=2";
        var availability=await session.Client.GetFromJsonAsync<AvailabilityResponse>(query); Assert.DoesNotContain(availability!.Drivers,x=>x.Id==driver); Assert.DoesNotContain(availability.Vehicles,x=>x.Id==vehicle);
        var excluding=await session.Client.GetFromJsonAsync<AvailabilityResponse>(query+$"&excludeLegId={s.Legs[0].Id}"); Assert.Contains(excluding!.Drivers,x=>x.Id==driver);
    }
    [SqlServerFact]
    public async Task Concurrent_incompatible_reservations_and_concurrent_confirmations_are_serialized()
    {
        using var a=await Login(); using var b=await Login();
        var created=await Task.WhenAll(a.SendAsync(HttpMethod.Post,"/api/services",Request()),b.SendAsync(HttpMethod.Post,"/api/services",Request()));
        try { Assert.Single(created,x=>x.StatusCode==HttpStatusCode.Created); Assert.Single(created,x=>x.StatusCode==HttpStatusCode.Conflict); } finally { foreach(var r in created)r.Dispose(); }
        var s=(await a.Client.GetFromJsonAsync<ServicePage>("/api/services"))!.Items.Single();
        var confirmations=await Task.WhenAll(a.SendAsync(HttpMethod.Post,$"/api/services/{s.Id}/confirm",new ConfirmServiceRequest(s.RowVersion)),b.SendAsync(HttpMethod.Post,$"/api/services/{s.Id}/confirm",new ConfirmServiceRequest(s.RowVersion)));
        try { Assert.All(confirmations,r=>Assert.Equal(HttpStatusCode.OK,r.StatusCode)); } finally { foreach(var r in confirmations)r.Dispose(); }
        await using var db=database.CreateContext(); Assert.Equal(1,await db.AccountsReceivable.CountAsync()); Assert.Equal(1,await db.AuditLogs.CountAsync(x=>x.EventType=="TransportServiceConfirmed"));
    }
    [SqlServerFact]
    public async Task Reservation_races_with_catalog_deactivation_and_capacity_changes_preserve_invariants()
    {
        using var a=await Login(); using var b=await Login();
        foreach(var (resource,id) in new[]{("drivers",driver),("vehicles",vehicle),("customers",customer)})
        {
            var results=await Task.WhenAll(a.SendAsync(HttpMethod.Post,"/api/services",Request()),b.SendAsync(HttpMethod.Patch,$"/api/{resource}/{id}/status",new{isActive=false}));
            try { Assert.All(results,r=>Assert.Contains(r.StatusCode,new[]{HttpStatusCode.Created,HttpStatusCode.OK,HttpStatusCode.Conflict})); Assert.False(results[0].StatusCode==HttpStatusCode.Created&&results[1].StatusCode==HttpStatusCode.OK); }
            finally {foreach(var r in results)r.Dispose();}
            var page=(await a.Client.GetFromJsonAsync<ServicePage>("/api/services"))!;
            foreach(var s in page.Items.Where(x=>x.Status==ServiceStatus.Pending)) await Operation(a,s,"cancel",new CancelServiceRequest(s.RowVersion,"Prueba de concurrencia"));
            using var on=await a.SendAsync(HttpMethod.Patch,$"/api/{resource}/{id}/status",new{isActive=true}); Assert.Equal(HttpStatusCode.OK,on.StatusCode);
        }
        var concurrent=await Task.WhenAll(a.SendAsync(HttpMethod.Post,"/api/services",Request()),b.SendAsync(HttpMethod.Put,$"/api/vehicles/{vehicle}",new{licensePlate="TEST",description="Prueba",capacity=1}));
        try { Assert.False(concurrent[0].StatusCode==HttpStatusCode.Created&&concurrent[1].StatusCode==HttpStatusCode.OK); Assert.Contains(concurrent[0].StatusCode,new[]{HttpStatusCode.Created,HttpStatusCode.Conflict}); Assert.Contains(concurrent[1].StatusCode,new[]{HttpStatusCode.OK,HttpStatusCode.Conflict}); }
        finally { foreach(var r in concurrent)r.Dispose(); }
        await using var db=database.CreateContext(); var capacity=(await db.Vehicles.FindAsync(vehicle))!.Capacity;
        Assert.False(await db.TransportServices.AnyAsync(s=>s.Status!=ServiceStatus.Cancelled&&s.PassengerCount>capacity&&db.ServiceLegs.Any(l=>l.TransportServiceId==s.Id&&l.VehicleId==vehicle)));
    }
    [SqlServerFact]
    public async Task Stale_edits_are_rejected_and_itinerary_type_changes_keep_cancelled_history()
    {
        using var session=await Login(); var s=await Create(session,Request(round:true)); var old=s.RowVersion; var returnId=s.Legs.Single(x=>x.LegType==LegType.Return).Id;
        using var edit=await session.SendAsync(HttpMethod.Put,$"/api/services/{s.Id}",Request() with { RowVersion=s.RowVersion }); s=await Body(edit); Assert.Single(s.Legs); Assert.Single(s.HistoricalLegs); Assert.Equal(returnId,s.HistoricalLegs[0].Id);
        using var stale=await session.SendAsync(HttpMethod.Put,$"/api/services/{s.Id}",Request() with { RowVersion=old }); Assert.Equal(HttpStatusCode.Conflict,stale.StatusCode);
        using var back=await session.SendAsync(HttpMethod.Put,$"/api/services/{s.Id}",Request(round:true) with { RowVersion=s.RowVersion }); s=await Body(back); Assert.Equal(2,s.Legs.Count); Assert.Empty(s.HistoricalLegs);
        s=await Operation(session,s,"confirm");
        using var immutable=await session.SendAsync(HttpMethod.Put,$"/api/services/{s.Id}",Request() with { RowVersion=s.RowVersion }); Assert.Equal(HttpStatusCode.Conflict,immutable.StatusCode);
        await using var db=database.CreateContext(); Assert.Equal(2,await db.ServiceLegs.CountAsync());
    }
    [SqlServerFact]
    public async Task Cancellation_permissions_voiding_history_and_repeated_effects_are_safe()
    {
        using var admin=await Login(); using var staff=await Login(true);
        var draft=await Create(staff); draft=await Operation(staff,draft,"cancel",new CancelServiceRequest(draft.RowVersion,"Prueba pendiente")); Assert.Equal(ServiceStatus.Cancelled,draft.Status); Assert.Null(draft.AccountReceivableId);
        var confirmed=await Operation(admin,await Create(admin),"confirm");
        using var denied=await staff.SendAsync(HttpMethod.Post,$"/api/services/{confirmed.Id}/cancel",new CancelServiceRequest(confirmed.RowVersion,"Prueba")); Assert.Equal(HttpStatusCode.Forbidden,denied.StatusCode);
        confirmed=await Operation(admin,confirmed,"cancel",new CancelServiceRequest(confirmed.RowVersion,"Prueba confirmada")); var version=confirmed.RowVersion;
        confirmed=await Operation(admin,confirmed,"cancel",new CancelServiceRequest(confirmed.RowVersion,"Prueba repetida")); Assert.Equal(version,confirmed.RowVersion); Assert.All(confirmed.Legs,l=>Assert.Equal(ServiceLegStatus.Cancelled,l.Status));
        await using var db=database.CreateContext(); Assert.True((await db.AccountsReceivable.FindAsync(confirmed.AccountReceivableId))!.IsVoided); Assert.Equal(2,await db.TransportServices.CountAsync());
        Assert.Equal(1,await db.AuditLogs.CountAsync(x=>x.EntityId==confirmed.Id&&x.EventType=="TransportServiceCancelled"));
        await Create(admin);
    }
    [SqlServerFact]
    public async Task Financial_activity_blocks_cancellation_in_both_canonical_association_paths()
    {
        using var session=await Login();
        foreach(var kind in new[]{"collection","income","payable","expense","accountExpense"})
        {
            var s=await Operation(session,await Create(session,Request(Array.IndexOf(new[]{"collection","income","payable","expense","accountExpense"},kind)*3)),"confirm");
            await using(var db=database.CreateContext())
            {
                var category=new ExpenseCategory("Prueba"); db.Add(category); var account=await db.AccountsReceivable.SingleAsync(x=>x.TransportServiceId==s.Id);
                if(kind=="collection")db.Add(IncomeTransaction.ForAccount(account,1,PaymentMethod.Cash,Time,"Prueba"));
                if(kind=="income")db.Add(IncomeTransaction.Standalone(1,Currency.DOP,PaymentMethod.Cash,Time,"Prueba",s.Id));
                if(kind is "payable" or "accountExpense") {var payable=new AccountPayable("Prueba","Prueba",1,Currency.DOP,transportServiceId:s.Id); db.Add(payable); if(kind=="accountExpense") {db.Add(ExpenseTransaction.ForAccount(payable,1,category.Id,PaymentMethod.Cash,Time,"Prueba")); payable.Void("Prueba histórica");}}
                if(kind=="expense")db.Add(ExpenseTransaction.Standalone(1,Currency.DOP,category.Id,PaymentMethod.Cash,Time,"Prueba",s.Id));
                await db.SaveChangesAsync();
            }
            using var denied=await session.SendAsync(HttpMethod.Post,$"/api/services/{s.Id}/cancel",new CancelServiceRequest(s.RowVersion,"Prueba")); Assert.Equal(HttpStatusCode.Conflict,denied.StatusCode);
        }
    }
    [SqlServerFact]
    public async Task Confirmation_rolls_back_when_audit_or_receivable_insertion_fails()
    {
        using var session=await Login(); var s=await Create(session);
        foreach(var table in new[]{"AuditLogs","AccountsReceivable"})
        {
            await using var db=database.CreateContext();
            var sql = table == "AuditLogs" ? "CREATE TRIGGER TestTransportFailure ON AuditLogs AFTER INSERT AS BEGIN THROW 51090, 'Test failure', 1; END" : "CREATE TRIGGER TestTransportFailure ON AccountsReceivable AFTER INSERT AS BEGIN THROW 51090, 'Test failure', 1; END";
            await db.Database.ExecuteSqlRawAsync(sql);
            try { using var response=await session.SendAsync(HttpMethod.Post,$"/api/services/{s.Id}/confirm",new ConfirmServiceRequest(s.RowVersion)); Assert.Equal(HttpStatusCode.ServiceUnavailable,response.StatusCode); }
            finally {await db.Database.ExecuteSqlRawAsync("DROP TRIGGER TestTransportFailure");}
            Assert.Empty(await db.AccountsReceivable.ToListAsync()); Assert.Equal(ServiceStatus.Pending,(await db.TransportServices.AsNoTracking().SingleAsync()).Status); Assert.All(await db.ServiceLegs.AsNoTracking().ToListAsync(),l=>Assert.Equal(ServiceLegStatus.Pending,l.Status));
            Assert.False(await db.AuditLogs.AnyAsync(x=>x.EventType=="TransportServiceConfirmed"));
        }
        await Operation(session,s,"confirm");
    }
    [SqlServerFact]
    public async Task Operational_order_invalid_transitions_and_idempotent_repeats_are_enforced()
    {
        using var session=await Login(); var s=await Create(session,Request(round:true));
        var outbound=s.Legs[0].Id;var back=s.Legs[1].Id;
        foreach(var op in new[]{$"legs/{outbound}/start",$"legs/{outbound}/complete"}) {using var denied=await session.SendAsync(HttpMethod.Post,$"/api/services/{s.Id}/{op}",new VersionRequest(s.RowVersion));Assert.Equal(HttpStatusCode.Conflict,denied.StatusCode);}
        s=await Operation(session,s,"confirm");
        using(var invalid=await session.SendAsync(HttpMethod.Post,$"/api/services/{s.Id}/legs/{back}/start",new VersionRequest(s.RowVersion)))Assert.Equal(HttpStatusCode.Conflict,invalid.StatusCode);
        s=await Operation(session,s,$"legs/{outbound}/start");var version=s.RowVersion;s=await Operation(session,s,$"legs/{outbound}/start");Assert.Equal(version,s.RowVersion);
        using(var denied=await session.SendAsync(HttpMethod.Post,$"/api/services/{s.Id}/cancel",new CancelServiceRequest(s.RowVersion,"Prueba")))Assert.Equal(HttpStatusCode.Conflict,denied.StatusCode);
        s=await Operation(session,s,$"legs/{outbound}/complete");version=s.RowVersion;s=await Operation(session,s,$"legs/{outbound}/complete");Assert.Equal(version,s.RowVersion);
        s=await Operation(session,s,$"legs/{back}/start");s=await Operation(session,s,$"legs/{back}/complete");Assert.Equal(ServiceStatus.Completed,s.Status);
    }
    [SqlServerFact]
    public async Task Service_codes_filters_and_scheduled_intervals_are_global_and_paginated()
    {
        using var session=await Login(); var first=await Create(session,Request(round:true));var second=await Create(session,Request(5) with {Currency=Currency.USD});
        Assert.NotEqual(first.Code,second.Code);Assert.StartsWith("SRV-",first.Code);Assert.Equal(30,first.Code.Length);
        var page=(await session.Client.GetFromJsonAsync<ServicePage>("/api/services?page=2&pageSize=1"))!;Assert.Equal(2,page.TotalCount);Assert.Single(page.Items);
        foreach(var query in new[]{"search="+first.Code,"search=Cliente&tripType=RoundTrip&currency=DOP&status=Pending&customerId="+customer,$"from={Uri.EscapeDataString(Time.AddHours(2).ToString("O"))}&to={Uri.EscapeDataString(Time.AddHours(3).ToString("O"))}"})
        {var found=(await session.Client.GetFromJsonAsync<ServicePage>("/api/services?"+query))!;Assert.Equal(1,found.TotalCount);Assert.Equal(first.Id,found.Items[0].Id);}
        foreach(var query in new[]{"page=0","pageSize=101","status=999","currency=999","from=2031-01-01T10:00:00","from=invalid","search="+new string('x',255)})
        {using var invalid=await session.Client.GetAsync("/api/services?"+query);Assert.Equal(HttpStatusCode.BadRequest,invalid.StatusCode);}
        using var missing=await session.Client.GetAsync("/api/services/"+Guid.NewGuid());Assert.Equal(HttpStatusCode.NotFound,missing.StatusCode);
    }
    [SqlServerFact]
    public async Task Every_mutation_requires_session_and_csrf_and_OpenApi_documents_contracts()
    {
        using var session=await Login();using var anonymous=new BrowserSession(factory);var s=await Create(session);
        foreach(var (method,path,body) in new (HttpMethod,string,object)[]{(HttpMethod.Post,"",Request()),(HttpMethod.Put,$"/{s.Id}",Request() with{RowVersion=s.RowVersion}),(HttpMethod.Post,$"/{s.Id}/confirm",new ConfirmServiceRequest(s.RowVersion)),(HttpMethod.Post,$"/{s.Id}/cancel",new CancelServiceRequest(s.RowVersion,"Prueba")),(HttpMethod.Post,$"/{s.Id}/legs/{s.Legs[0].Id}/start",new VersionRequest(s.RowVersion)),(HttpMethod.Post,$"/{s.Id}/legs/{s.Legs[0].Id}/complete",new VersionRequest(s.RowVersion))})
        {using var auth=await anonymous.SendAsync(method,"/api/services"+path,body,false);Assert.Equal(HttpStatusCode.Unauthorized,auth.StatusCode);using var csrf=await session.SendAsync(method,"/api/services"+path,body,false);Assert.Equal(HttpStatusCode.Forbidden,csrf.StatusCode);}
        using var deleted=await session.SendAsync(HttpMethod.Delete,$"/api/services/{s.Id}");Assert.Equal(HttpStatusCode.MethodNotAllowed,deleted.StatusCode);
        var spec=(await session.Client.GetFromJsonAsync<JsonElement>("/openapi/v1.json")).GetProperty("paths");Assert.True(spec.TryGetProperty("/api/services/availability",out _));
        var post=spec.GetProperty("/api/services/{id}/confirm").GetProperty("post");Assert.True(post.TryGetProperty("security",out _));Assert.Contains(post.GetProperty("parameters").EnumerateArray(),p=>p.GetProperty("name").GetString()=="X-CSRF-TOKEN");
        foreach(var path in new[]{"/api/services",$"/api/services/{s.Id}","/api/services/availability?passengerCount=1"}) {using var response=await anonymous.Client.GetAsync(path);Assert.Equal(HttpStatusCode.Unauthorized,response.StatusCode);}
    }

    [SqlServerFact]
    public async Task Concurrent_pending_assignments_and_codes_are_safe_and_completed_history_does_not_reserve()
    {
        using var a=await Login();using var b=await Login();
        var one=await Create(a,Request(assigned:false));var two=await Create(b,Request(assigned:false));
        var assigned=await Task.WhenAll(a.SendAsync(HttpMethod.Put,$"/api/services/{one.Id}",Request() with{RowVersion=one.RowVersion}),b.SendAsync(HttpMethod.Put,$"/api/services/{two.Id}",Request() with{RowVersion=two.RowVersion}));
        ServiceResponse winner;
        try {Assert.Single(assigned,r=>r.StatusCode==HttpStatusCode.OK);Assert.Single(assigned,r=>r.StatusCode==HttpStatusCode.Conflict);winner=await Body(assigned.Single(r=>r.StatusCode==HttpStatusCode.OK));}
        finally {foreach(var response in assigned)response.Dispose();}
        winner=await Operation(a,winner,"confirm");winner=await Operation(a,winner,$"legs/{winner.Legs[0].Id}/start");winner=await Operation(a,winner,$"legs/{winner.Legs[0].Id}/complete");
        await Create(a); // Completed leg no longer reserves its old interval.
        var codes=await Task.WhenAll(Enumerable.Range(0,8).Select(_=>Create(a,Request(assigned:false))));
        Assert.Equal(8,codes.Select(x=>x.Code).Distinct().Count());
    }

    [SqlServerFact]
    public async Task Confirmation_revalidates_external_inactive_resources_and_capacity_and_invalidates_stale_versions()
    {
        using var session=await Login();var s=await Create(session);
        foreach(var table in new[]{"Customers","Drivers","Vehicles"})
        {
            await using var db=database.CreateContext();
            var sql=table switch{"Customers"=>"UPDATE Customers SET IsActive=0","Drivers"=>"UPDATE Drivers SET IsActive=0",_=>"UPDATE Vehicles SET IsActive=0"};
            await db.Database.ExecuteSqlRawAsync(sql);
            using(var invalid=await session.SendAsync(HttpMethod.Post,$"/api/services/{s.Id}/confirm",new ConfirmServiceRequest(s.RowVersion)))Assert.Equal(HttpStatusCode.Conflict,invalid.StatusCode);
            await db.Database.ExecuteSqlRawAsync(table switch{"Customers"=>"UPDATE Customers SET IsActive=1","Drivers"=>"UPDATE Drivers SET IsActive=1",_=>"UPDATE Vehicles SET IsActive=1"});
            Assert.Empty(await db.AccountsReceivable.ToListAsync());
        }
        await using(var db=database.CreateContext()) {await db.Database.ExecuteSqlRawAsync("UPDATE Vehicles SET Capacity=1");using var invalid=await session.SendAsync(HttpMethod.Post,$"/api/services/{s.Id}/confirm",new ConfirmServiceRequest(s.RowVersion));Assert.Equal(HttpStatusCode.Conflict,invalid.StatusCode);await db.Database.ExecuteSqlRawAsync("UPDATE Vehicles SET Capacity=10");}
        using(var missing=await session.SendAsync(HttpMethod.Post,$"/api/services/{s.Id}/confirm",new ConfirmServiceRequest(null)))Assert.Equal(HttpStatusCode.BadRequest,missing.StatusCode);
        var original=s.RowVersion;s=await Operation(session,s,"confirm");
        using var stale=await session.SendAsync(HttpMethod.Post,$"/api/services/{s.Id}/legs/{s.Legs[0].Id}/start",new VersionRequest(original));Assert.Equal(HttpStatusCode.Conflict,stale.StatusCode);
    }
}
