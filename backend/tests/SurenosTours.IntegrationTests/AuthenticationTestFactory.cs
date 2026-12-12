using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Configuration;
using SurenosTours.Application.Security;
using SurenosTours.Infrastructure.Persistence;

namespace SurenosTours.IntegrationTests;

internal sealed class AuthenticationTestFactory(string connectionString, string environment = "Development", IReadOnlyDictionary<string,string?>? configuration = null)
    : WebApplicationFactory<Program>
{
    public TestTimeProvider Clock { get; } = new();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment(environment);
        if (configuration is not null) builder.ConfigureAppConfiguration((_, config) => config.AddInMemoryCollection(configuration));
        builder.ConfigureServices(services =>
        {
            // Replace all DbContext configuration, so no test can use the permanent development database.
            services.RemoveAll<ApplicationDbContext>();
            services.RemoveAll<DbContextOptions<ApplicationDbContext>>();
            services.RemoveAll<IDbContextOptionsConfiguration<ApplicationDbContext>>();
            services.AddDbContext<ApplicationDbContext>(options => options.UseSqlServer(connectionString));
            services.PostConfigure<CookieAuthenticationOptions>(IdentityConstants.ApplicationScheme,
                options => options.TimeProvider = Clock);
        });
    }

    public HttpClient NewClient(bool cookies = true) => CreateClient(new WebApplicationFactoryClientOptions
    {
        BaseAddress = new Uri("https://localhost"), AllowAutoRedirect = false, HandleCookies = cookies
    });
}

internal sealed class TestTimeProvider : TimeProvider
{
    private DateTimeOffset _now = DateTimeOffset.UtcNow;
    public override DateTimeOffset GetUtcNow() => _now;
    public void Advance(TimeSpan interval) => _now += interval;
}

internal sealed class BrowserSession(AuthenticationTestFactory factory) : IDisposable
{
    public HttpClient Client { get; } = factory.NewClient();
    public string? CsrfToken { get; private set; }

    public async Task RefreshCsrfAsync()
    {
        using var response = await Client.GetAsync("/api/auth/csrf");
        response.EnsureSuccessStatusCode();
        var payload = await response.Content.ReadFromJsonAsync<JsonElement>();
        CsrfToken = payload.GetProperty("token").GetString();
    }

    public async Task<HttpResponseMessage> SendAsync(HttpMethod method, string path, object? body = null, bool csrf = true)
    {
        using var request = new HttpRequestMessage(method, path);
        if (body is not null) request.Content = JsonContent.Create(body, body.GetType());
        if (csrf && CsrfToken is not null) request.Headers.Add("X-CSRF-TOKEN", CsrfToken);
        return await Client.SendAsync(request);
    }

    public async Task<HttpResponseMessage> LoginAsync(string email, string password)
    {
        await RefreshCsrfAsync();
        var response = await SendAsync(HttpMethod.Post, "/api/auth/login", new LoginRequest { Email = email, Password = password });
        if (response.IsSuccessStatusCode) await RefreshCsrfAsync();
        return response;
    }

    public void Dispose() => Client.Dispose();
}
