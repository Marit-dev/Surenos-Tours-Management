using System.Net;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using SurenosTours.Application.Security;
using Xunit;

namespace SurenosTours.IntegrationTests;

public sealed class ProductionHostingTests
{
    [SqlServerFact]
    public async Task Production_SQL_readiness_login_and_CSRF_work_with_secure_cookies()
    {
        var database=new SqlServerDatabaseFixture();
        await database.InitializeAsync();
        try
        {
            using var factory=new AuthenticationTestFactory(database.ConnectionString,"Production");
            var password=Guid.NewGuid().ToString("N")+"!aA9";
            await using(var scope=factory.Services.CreateAsyncScope())
            {
                var result=await scope.ServiceProvider.GetRequiredService<ISecurityInitializer>().BootstrapAdministratorAsync(new BootstrapAdministratorRequest { Email="production-test@example.test", DisplayName="Producción de prueba", Password=password },default);
                Assert.True(result.Succeeded);
            }
            using var session=new BrowserSession(factory);
            using var login=await session.LoginAsync("production-test@example.test",password);
            Assert.Equal(HttpStatusCode.OK,login.StatusCode);
            Assert.Contains(login.Headers.GetValues("Set-Cookie"), value=>value.Contains("__Host-SurenosTours.Session=") && value.Contains("secure",StringComparison.OrdinalIgnoreCase) && value.Contains("httponly",StringComparison.OrdinalIgnoreCase) && value.Contains("samesite=strict",StringComparison.OrdinalIgnoreCase));
            using var ready=await session.Client.GetAsync("/health/ready"); Assert.Equal(HttpStatusCode.OK,ready.StatusCode);
            using var rejected=await session.SendAsync(HttpMethod.Post,"/api/expense-categories",new {name="Categoría de prueba"},csrf:false); Assert.Equal(HttpStatusCode.Forbidden,rejected.StatusCode);
            using var accepted=await session.SendAsync(HttpMethod.Post,"/api/expense-categories",new {name="Categoría de prueba"}); Assert.Equal(HttpStatusCode.Created,accepted.StatusCode);
            foreach(var path in new[]{"/api/dashboard/summary","/api/reports/services","/api/reports/cash-flow?currency=1","/api/reports/accounts-receivable","/api/reports/accounts-payable"})
            { using var response=await session.Client.GetAsync(path); Assert.Equal(HttpStatusCode.OK,response.StatusCode); }
        }
        finally { await database.DisposeAsync(); }
    }

    [Fact]
    public async Task Production_serves_spa_routes_but_never_api_or_missing_assets()
    {
        var root = Path.Combine(Path.GetTempPath(), "SurenosTours_Static_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        await File.WriteAllTextAsync(Path.Combine(root, "index.html"), "<html lang='es'>SPA-PRODUCTION-TEST</html>");
        try
        {
            using var factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder => builder.UseEnvironment("Production").UseWebRoot(root));
            using var client = factory.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost"), AllowAutoRedirect = false });
            foreach (var path in new[] { "/", "/iniciar-sesion", "/ingresos", "/reportes/servicios" })
            {
                using var response = await client.GetAsync(path);
                Assert.Equal(HttpStatusCode.OK, response.StatusCode);
                Assert.Contains("SPA-PRODUCTION-TEST", await response.Content.ReadAsStringAsync());
                Assert.Contains("nosniff", response.Headers.GetValues("X-Content-Type-Options"));
            }
            foreach (var path in new[] { "/api/no-existe", "/api/no-existe.json", "/assets/no-existe.js", "/openapi/v1.json", "/api/demo/identity" })
            {
                using var response = await client.GetAsync(path);
                Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
                Assert.DoesNotContain("SPA-PRODUCTION-TEST", await response.Content.ReadAsStringAsync());
            }
            using var anonymous = await client.GetAsync("/api/auth/me");
            Assert.Equal(HttpStatusCode.Unauthorized, anonymous.StatusCode);
            using var wrongMethod = await client.PostAsync("/api/auth/me",null);
            Assert.Equal(HttpStatusCode.MethodNotAllowed,wrongMethod.StatusCode);
            using var live = await client.GetAsync("/health");
            Assert.Equal(HttpStatusCode.OK, live.StatusCode);
        }
        finally { Directory.Delete(root, true); }
    }
}
