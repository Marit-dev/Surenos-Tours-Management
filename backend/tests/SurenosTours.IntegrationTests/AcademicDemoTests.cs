using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using SurenosTours.Application.Security;
using SurenosTours.Infrastructure.Identity;
using Xunit;

namespace SurenosTours.IntegrationTests;

public sealed class AcademicDemoTests : IAsyncLifetime
{
    private readonly SqlServerDatabaseFixture database = new();
    private readonly string password = Guid.NewGuid().ToString("N")+"!aA9";
    private readonly string ownerPassword = Guid.NewGuid().ToString("N")+"!aA9";
    private const string Email="visitor@example.test";
    private AuthenticationTestFactory factory=null!;
    private Guid publicId;
    private Dictionary<string,string?> Configuration(bool enabled=true) => new()
    {
        ["Demo:Enabled"]=enabled.ToString(), ["Demo:PublicAccessEnabled"]=enabled.ToString(),
        ["Demo:PublicEmail"]=Email,["Demo:PublicPassword"]=password,["Demo:InstanceId"]=Guid.NewGuid().ToString(),
        ["Contact:FacebookUrl"]="javascript:alert(1)",["Contact:InstagramUrl"]="https://unverified.example.test/profile"
    };
    public async Task InitializeAsync()
    {
        if(string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("SURENOS_TEST_SQLSERVER")))return;
        await database.InitializeAsync();
        factory=new AuthenticationTestFactory(database.ConnectionString,"Production",Configuration());
        await using var scope=factory.Services.CreateAsyncScope();
        var bootstrap=await scope.ServiceProvider.GetRequiredService<ISecurityInitializer>().BootstrapAdministratorAsync(new BootstrapAdministratorRequest {DisplayName="Operador sintético",Email="operator@example.test",Password=ownerPassword},default);
        Assert.True(bootstrap.Succeeded);
        var created=await scope.ServiceProvider.GetRequiredService<IUserAdministration>().CreateAsync(bootstrap.Value!.UserId!.Value,new CreateUserRequest {DisplayName="Visitante sintético",Email=Email,Password=password,Role=SecurityRoles.Administrative},default);
        Assert.True(created.Succeeded);publicId=created.Value!.Id;
    }
    public async Task DisposeAsync(){if(factory is not null)await factory.DisposeAsync();await database.DisposeAsync();}

    [SqlServerFact]
    public async Task Public_credentials_are_explicit_and_never_expose_an_administrator_or_server_secrets()
    {
        using var client=factory.NewClient();
        var response=await client.GetAsync("/api/public/access");
        var data=await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(password,data.GetProperty("demonstration").GetProperty("password").GetString());
        Assert.Empty(data.GetProperty("contacts").EnumerateArray());
        Assert.Contains("no-store",response.Headers.CacheControl!.ToString());
        await using(var scope=factory.Services.CreateAsyncScope())
        {
            var users=scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            var user=(await users.FindByIdAsync(publicId.ToString()))!;
            Assert.True((await users.RemoveFromRoleAsync(user,SecurityRoles.Administrative)).Succeeded);
            Assert.True((await users.AddToRoleAsync(user,SecurityRoles.Administrator)).Succeeded);
        }
        data=await client.GetFromJsonAsync<JsonElement>("/api/public/access");
        Assert.Equal(JsonValueKind.Null,data.GetProperty("demonstration").ValueKind);
        await using var commercial=new AuthenticationTestFactory(database.ConnectionString,"Production",Configuration(false));
        using var commercialClient=commercial.NewClient();
        var commercialJson=await commercialClient.GetStringAsync("/api/public/access");
        Assert.DoesNotContain(password,commercialJson);Assert.DoesNotContain(Email,commercialJson);
    }

    [SqlServerFact]
    public async Task Shared_account_keeps_real_auth_CSRF_permissions_and_cannot_be_locked_or_changed_by_visitors()
    {
        using var owner=new BrowserSession(factory);using var first=new BrowserSession(factory);using var second=new BrowserSession(factory);
        using var ownerLogin=await owner.LoginAsync("operator@example.test",ownerPassword);Assert.Equal(HttpStatusCode.OK,ownerLogin.StatusCode);
        using var firstLogin=await first.LoginAsync(Email,password);Assert.Equal(HttpStatusCode.OK,firstLogin.StatusCode);
        using var secondLogin=await second.LoginAsync(Email,password);Assert.Equal(HttpStatusCode.OK,secondLogin.StatusCode);
        using var change=await first.SendAsync(HttpMethod.Post,"/api/auth/change-password",new {currentPassword=password,newPassword=Guid.NewGuid().ToString("N")+"!aA9"});Assert.Equal(HttpStatusCode.Forbidden,change.StatusCode);
        using var noCsrf=await first.SendAsync(HttpMethod.Post,"/api/expense-categories",new{name="Sin CSRF"},csrf:false);Assert.Equal(HttpStatusCode.Forbidden,noCsrf.StatusCode);
        using var usersResponse=await first.Client.GetAsync("/api/users");Assert.Equal(HttpStatusCode.Forbidden,usersResponse.StatusCode);
        using var voided=await first.SendAsync(HttpMethod.Post,$"/api/incomes/{Guid.NewGuid()}/void",new{rowVersion="AAAAAAA=",reason="Prueba"});Assert.Equal(HttpStatusCode.Forbidden,voided.StatusCode);
        foreach(var path in new[]{"/api/dashboard/summary","/api/reports/services","/api/reports/cash-flow?currency=1","/api/reports/accounts-receivable","/api/reports/accounts-payable"})
        {using var read=await first.Client.GetAsync(path);Assert.Equal(HttpStatusCode.OK,read.StatusCode);}
        for(var i=0;i<6;i++){using var wrong=await first.SendAsync(HttpMethod.Post,"/api/auth/login",new{email=Email,password=Guid.NewGuid().ToString("N")+"!aA9"});Assert.Equal(HttpStatusCode.Unauthorized,wrong.StatusCode);}
        using var afterFailures=await first.LoginAsync(Email,password);Assert.Equal(HttpStatusCode.OK,afterFailures.StatusCode);
        using var logout=await first.SendAsync(HttpMethod.Post,"/api/auth/logout",new{});Assert.Equal(HttpStatusCode.NoContent,logout.StatusCode);
        using var current=await second.Client.GetAsync("/api/auth/me");Assert.Equal(HttpStatusCode.OK,current.StatusCode);
        using var reset=await owner.SendAsync(HttpMethod.Post,$"/api/users/{publicId}/reset-password",new{newPassword=Guid.NewGuid().ToString("N")+"!aA9"});Assert.Equal(HttpStatusCode.Forbidden,reset.StatusCode);
        using var status=await owner.SendAsync(HttpMethod.Patch,$"/api/users/{publicId}/status",new{isActive=false});Assert.Equal(HttpStatusCode.Forbidden,status.StatusCode);
        using var role=await owner.SendAsync(HttpMethod.Patch,$"/api/users/{publicId}/role",new{role="Administrator"});Assert.Equal(HttpStatusCode.Forbidden,role.StatusCode);
        using var update=await owner.SendAsync(HttpMethod.Put,$"/api/users/{publicId}",new{displayName="Cambio",email="changed@example.test"});Assert.Equal(HttpStatusCode.Forbidden,update.StatusCode);
    }

    [SqlServerFact]
    public async Task Public_write_budget_is_shared_and_reads_remain_available()
    {
        using var visitor=new BrowserSession(factory);using var login=await visitor.LoginAsync(Email,password);Assert.Equal(HttpStatusCode.OK,login.StatusCode);
        for(var i=0;i<20;i++){using var created=await visitor.SendAsync(HttpMethod.Post,"/api/expense-categories",new{name="Categoría sintética "+i});Assert.Equal(HttpStatusCode.Created,created.StatusCode);}
        using var limited=await visitor.SendAsync(HttpMethod.Post,"/api/expense-categories",new{name="Exceso sintético"});Assert.Equal(HttpStatusCode.TooManyRequests,limited.StatusCode);
        using var read=await visitor.Client.GetAsync("/api/expense-categories");Assert.Equal(HttpStatusCode.OK,read.StatusCode);
    }

    [Fact]
    public void Disclosure_requires_both_demo_switches_and_a_synthetic_account()
    {
        var config=Configuration();config["Demo:Enabled"]="false";
        var settings=new AcademicDemoAccess(new ConfigurationBuilder().AddInMemoryCollection(config).Build());
        Assert.False(settings.Enabled);Assert.Empty(settings.Password);Assert.Throws<InvalidOperationException>(settings.Validate);
        config["Demo:Enabled"]="true";config["Demo:PublicEmail"]="owner@real-company.invalid";
        settings=new AcademicDemoAccess(new ConfigurationBuilder().AddInMemoryCollection(config).Build());Assert.Throws<InvalidOperationException>(settings.Validate);
    }
}
