using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SurenosTours.Application.Security;
using SurenosTours.Infrastructure.Persistence;
using Xunit;

namespace SurenosTours.IntegrationTests;

public sealed class AuthenticationTests : IAsyncLifetime
{
    private readonly SqlServerDatabaseFixture _database = new();
    private AuthenticationTestFactory _factory = null!;
    private Guid _ownerId;
    private readonly string _ownerPassword = Credential();
    private const string OwnerEmail = "owner@example.test";

    private static string Credential() => Guid.NewGuid().ToString("N") + "!aA9";

    public async Task InitializeAsync()
    {
        if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("SURENOS_TEST_SQLSERVER"))) return;
        await _database.InitializeAsync();
        try
        {
            _factory = new AuthenticationTestFactory(_database.ConnectionString);
            await using var scope = _factory.Services.CreateAsyncScope();
            var initializer = scope.ServiceProvider.GetRequiredService<ISecurityInitializer>();
            var result = await initializer.BootstrapAdministratorAsync(new BootstrapAdministratorRequest
            {
                Email = OwnerEmail, DisplayName = "Test owner", Password = _ownerPassword
            }, CancellationToken.None);
            Assert.True(result.Succeeded, result.Failure?.Code);
            _ownerId = result.Value!.UserId!.Value;
        }
        catch
        {
            if (_factory is not null) await _factory.DisposeAsync();
            await _database.DisposeAsync();
            throw;
        }
    }

    public async Task DisposeAsync()
    {
        if (_factory is not null) await _factory.DisposeAsync();
        await _database.DisposeAsync();
    }

    [SqlServerFact]
    public async Task Server_filters_apply_before_count_and_pagination_and_preserve_permissions()
    {
        using var administrator = await AdministratorAsync();
        var password = Credential();
        var first = await CreateUserAsync(administrator, "filter-a@example.test", password);
        var second = await CreateUserAsync(administrator, "filter-b@example.test", Credential());
        using var disable = await administrator.SendAsync(HttpMethod.Patch, $"/api/users/{second.Id}/status", new UserStatusRequest { IsActive = false });
        Assert.Equal(HttpStatusCode.NoContent, disable.StatusCode);
        using var response = await administrator.Client.GetAsync("/api/users?search=FILTER-&pageSize=1&page=2");
        var page = (await response.Content.ReadFromJsonAsync<UserPage>())!;
        Assert.Equal(2, page.TotalCount);
        Assert.Equal(second.Id, Assert.Single(page.Items).Id);
        using var inactive = await administrator.Client.GetAsync("/api/users?search=filter-&isActive=false&pageSize=1");
        var filtered = (await inactive.Content.ReadFromJsonAsync<UserPage>())!;
        Assert.Equal(1, filtered.TotalCount);
        Assert.Equal(second.Id, Assert.Single(filtered.Items).Id);
        using var active = await administrator.Client.GetAsync("/api/users?search=filter-&isActive=true");
        Assert.Equal(first.Id, Assert.Single((await active.Content.ReadFromJsonAsync<UserPage>())!.Items).Id);
        using var name = await administrator.Client.GetAsync("/api/users?search=Test%20employee");
        Assert.Equal(2, (await name.Content.ReadFromJsonAsync<UserPage>())!.TotalCount);
        using var literal = await administrator.Client.GetAsync("/api/users?search=%25");
        Assert.Equal(0, (await literal.Content.ReadFromJsonAsync<UserPage>())!.TotalCount);
        using var invalid = await administrator.Client.GetAsync("/api/users?search=" + new string('a', 255));
        Assert.Equal(HttpStatusCode.BadRequest, invalid.StatusCode);
        using var employee = new BrowserSession(_factory);
        using var login = await employee.LoginAsync(first.Email, password);
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        using var forbidden = await employee.Client.GetAsync("/api/users?search=filter-&isActive=true");
        Assert.Equal(HttpStatusCode.Forbidden, forbidden.StatusCode);
    }

    private async Task<BrowserSession> AdministratorAsync()
    {
        var session = new BrowserSession(_factory);
        using var login = await session.LoginAsync(OwnerEmail, _ownerPassword);
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        return session;
    }

    private static async Task<UserResponse> CreateUserAsync(BrowserSession administrator, string email, string password,
        string role = SecurityRoles.Administrative)
    {
        using var response = await administrator.SendAsync(HttpMethod.Post, "/api/users", new CreateUserRequest
        {
            Email = email, DisplayName = "Test employee", Password = password, Role = role
        });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<UserResponse>())!;
    }

    [SqlServerFact]
    public async Task Login_and_me_return_only_public_user_data_and_HttpOnly_cookie()
    {
        using var session = new BrowserSession(_factory);
        using var login = await session.LoginAsync(OwnerEmail, _ownerPassword);
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        var payload = await login.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(_ownerId, payload.GetProperty("id").GetGuid());
        Assert.False(payload.TryGetProperty("passwordHash", out _));
        Assert.False(payload.TryGetProperty("securityStamp", out _));
        Assert.False(payload.TryGetProperty("token", out _));
        var cookies = string.Join(";", login.Headers.GetValues("Set-Cookie"));
        Assert.Contains("httponly", cookies, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("samesite=strict", cookies, StringComparison.OrdinalIgnoreCase);
        using var me = await session.Client.GetAsync("/api/auth/me");
        Assert.Equal(HttpStatusCode.OK, me.StatusCode);
        Assert.Contains("no-store", me.Headers.CacheControl!.ToString());
    }

    [SqlServerFact]
    public async Task Missing_or_invalid_credentials_have_the_same_failure_without_email_enumeration()
    {
        using var session = new BrowserSession(_factory);
        using var unknown = await session.LoginAsync("unknown@example.test", Credential());
        using var wrong = await session.LoginAsync(OwnerEmail, Credential());
        Assert.Equal(HttpStatusCode.Unauthorized, unknown.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, wrong.StatusCode);
        var unknownProblem = await unknown.Content.ReadFromJsonAsync<JsonElement>();
        var wrongProblem = await wrong.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(unknownProblem.GetProperty("code").GetString(), wrongProblem.GetProperty("code").GetString());
        Assert.Equal(unknownProblem.GetProperty("title").GetString(), wrongProblem.GetProperty("title").GetString());
        Assert.DoesNotContain(OwnerEmail, wrongProblem.ToString());
        Assert.DoesNotContain(_ownerPassword, wrongProblem.ToString());
    }

    [SqlServerFact]
    public async Task Anonymous_requests_cannot_access_private_endpoints_or_public_registration()
    {
        using var session = new BrowserSession(_factory);
        foreach (var path in new[] { "/api/auth/me", "/api/users", $"/api/users/{_ownerId}" })
        {
            using var response = await session.Client.GetAsync(path);
            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
            Assert.False(response.Headers.Contains("Location"));
        }
        using var register = await session.SendAsync(HttpMethod.Post, "/api/auth/register", new { });
        Assert.Equal(HttpStatusCode.NotFound, register.StatusCode);
    }

    [SqlServerFact]
    public async Task Login_and_logout_require_valid_CSRF_including_identity_binding()
    {
        using var session = new BrowserSession(_factory);
        using var missing = await session.SendAsync(HttpMethod.Post, "/api/auth/login",
            new LoginRequest { Email = OwnerEmail, Password = _ownerPassword }, csrf: false);
        Assert.Equal(HttpStatusCode.Forbidden, missing.StatusCode);
        await session.RefreshCsrfAsync();
        var anonymousToken = session.CsrfToken;
        using var login = await session.SendAsync(HttpMethod.Post, "/api/auth/login",
            new LoginRequest { Email = OwnerEmail, Password = _ownerPassword });
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        using var staleToken = await session.SendAsync(HttpMethod.Post, "/api/auth/logout");
        Assert.Equal(HttpStatusCode.Forbidden, staleToken.StatusCode);
        await session.RefreshCsrfAsync();
        Assert.NotEqual(anonymousToken, session.CsrfToken);
        using var missingLogout = await session.SendAsync(HttpMethod.Post, "/api/auth/logout", csrf: false);
        Assert.Equal(HttpStatusCode.Forbidden, missingLogout.StatusCode);
        using var other = new BrowserSession(_factory);
        await other.RefreshCsrfAsync();
        using var forged = new HttpRequestMessage(HttpMethod.Post, "/api/auth/logout");
        forged.Headers.Add("X-CSRF-TOKEN", other.CsrfToken);
        using var forgedResponse = await session.Client.SendAsync(forged);
        Assert.Equal(HttpStatusCode.Forbidden, forgedResponse.StatusCode);
    }

    [SqlServerFact]
    public async Task Every_user_mutation_and_password_change_requires_CSRF()
    {
        using var administrator = await AdministratorAsync();
        foreach (var (method, path, body) in new (HttpMethod, string, object)[]
        {
            (HttpMethod.Post, "/api/users", new CreateUserRequest { Email = "user@example.test", DisplayName = "User", Password = Credential(), Role = SecurityRoles.Administrative }),
            (HttpMethod.Put, $"/api/users/{_ownerId}", new UpdateUserRequest { Email = OwnerEmail, DisplayName = "Owner" }),
            (HttpMethod.Patch, $"/api/users/{_ownerId}/status", new UserStatusRequest { IsActive = false }),
            (HttpMethod.Patch, $"/api/users/{_ownerId}/role", new UserRoleRequest { Role = SecurityRoles.Administrative }),
            (HttpMethod.Post, $"/api/users/{_ownerId}/reset-password", new ResetPasswordRequest { NewPassword = Credential() }),
            (HttpMethod.Post, "/api/auth/change-password", new ChangePasswordRequest { CurrentPassword = _ownerPassword, NewPassword = Credential() })
        })
        {
            using var response = await administrator.SendAsync(method, path, body, csrf: false);
            Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        }
    }

    [SqlServerFact]
    public async Task Five_failed_attempts_lock_the_account_even_with_a_correct_password()
    {
        using var session = new BrowserSession(_factory);
        for (var i = 0; i < 5; i++)
        {
            using var wrong = await session.LoginAsync(OwnerEmail, Credential());
            Assert.Equal(HttpStatusCode.Unauthorized, wrong.StatusCode);
        }
        using var locked = await session.LoginAsync(OwnerEmail, _ownerPassword);
        Assert.Equal(HttpStatusCode.Unauthorized, locked.StatusCode);
        await using var context = _database.CreateContext();
        var user = await context.Users.SingleAsync(x => x.Id == _ownerId);
        Assert.True(user.LockoutEnabled);
        Assert.True(user.LockoutEnd > DateTimeOffset.UtcNow);
    }

    [SqlServerFact]
    public async Task Login_is_rate_limited_without_HTML_redirects()
    {
        using var session = new BrowserSession(_factory);
        HttpStatusCode status = HttpStatusCode.OK;
        for (var i = 0; i < 11; i++)
        {
            using var response = await session.LoginAsync("unknown@example.test", Credential());
            status = response.StatusCode;
        }
        Assert.Equal(HttpStatusCode.TooManyRequests, status);
    }

    [SqlServerFact]
    public async Task Lockout_revokes_existing_sessions_even_after_the_lockout_expires()
    {
        using var existing = await AdministratorAsync();
        using var attempts = new BrowserSession(_factory);
        for (var i = 0; i < 5; i++)
        {
            using var failed = await attempts.LoginAsync(OwnerEmail, Credential());
            Assert.Equal(HttpStatusCode.Unauthorized, failed.StatusCode);
        }
        await using var context = _database.CreateContext();
        var past = DateTimeOffset.UtcNow.AddMinutes(-1);
        await context.Database.ExecuteSqlInterpolatedAsync($"UPDATE AspNetUsers SET LockoutEnd = {past} WHERE Id = {_ownerId}");
        using var stale = await existing.Client.GetAsync("/api/auth/me");
        Assert.Equal(HttpStatusCode.Unauthorized, stale.StatusCode);
        Assert.True(await context.AuditLogs.AnyAsync(x => x.EntityId == _ownerId && x.EventType == "UserLockedOut"));
    }

    [SqlServerFact]
    public async Task Disabled_users_cannot_login_and_existing_sessions_stay_revoked_after_reactivation()
    {
        using var administrator = await AdministratorAsync();
        var password = Credential();
        var user = await CreateUserAsync(administrator, "employee@example.test", password);
        using var employee = new BrowserSession(_factory);
        using var login = await employee.LoginAsync(user.Email, password);
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        using var disable = await administrator.SendAsync(HttpMethod.Patch, $"/api/users/{user.Id}/status",
            new UserStatusRequest { IsActive = false });
        Assert.Equal(HttpStatusCode.NoContent, disable.StatusCode);
        using var disabledLogin = new BrowserSession(_factory);
        using var failed = await disabledLogin.LoginAsync(user.Email, password);
        Assert.Equal(HttpStatusCode.Unauthorized, failed.StatusCode);
        using var enable = await administrator.SendAsync(HttpMethod.Patch, $"/api/users/{user.Id}/status",
            new UserStatusRequest { IsActive = true });
        Assert.Equal(HttpStatusCode.NoContent, enable.StatusCode);
        using var revoked = await employee.Client.GetAsync("/api/auth/me");
        Assert.Equal(HttpStatusCode.Unauthorized, revoked.StatusCode);
    }

    [SqlServerFact]
    public async Task Logout_revokes_sessions_in_other_browsers()
    {
        using var first = await AdministratorAsync();
        using var second = await AdministratorAsync();
        using var logout = await first.SendAsync(HttpMethod.Post, "/api/auth/logout");
        Assert.Equal(HttpStatusCode.NoContent, logout.StatusCode);
        using var self = await first.Client.GetAsync("/api/auth/me");
        using var other = await second.Client.GetAsync("/api/auth/me");
        Assert.Equal(HttpStatusCode.Unauthorized, self.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, other.StatusCode);
    }

    [SqlServerFact]
    public async Task Password_change_verifies_current_password_and_revokes_all_sessions()
    {
        using var first = await AdministratorAsync();
        using var second = await AdministratorAsync();
        var replacement = Credential();
        using var wrong = await first.SendAsync(HttpMethod.Post, "/api/auth/change-password",
            new ChangePasswordRequest { CurrentPassword = Credential(), NewPassword = replacement });
        Assert.Equal(HttpStatusCode.BadRequest, wrong.StatusCode);
        using var changed = await first.SendAsync(HttpMethod.Post, "/api/auth/change-password",
            new ChangePasswordRequest { CurrentPassword = _ownerPassword, NewPassword = replacement });
        Assert.Equal(HttpStatusCode.NoContent, changed.StatusCode);
        using var revoked = await second.Client.GetAsync("/api/auth/me");
        Assert.Equal(HttpStatusCode.Unauthorized, revoked.StatusCode);
        using var newSession = new BrowserSession(_factory);
        using var oldLogin = await newSession.LoginAsync(OwnerEmail, _ownerPassword);
        Assert.Equal(HttpStatusCode.Unauthorized, oldLogin.StatusCode);
        using var newLogin = await newSession.LoginAsync(OwnerEmail, replacement);
        Assert.Equal(HttpStatusCode.OK, newLogin.StatusCode);
    }

    [SqlServerFact]
    public async Task Administrative_cannot_manage_users_and_role_changes_revoke_stale_authority()
    {
        using var administrator = await AdministratorAsync();
        var password = Credential();
        var user = await CreateUserAsync(administrator, "employee@example.test", password);
        using var employee = new BrowserSession(_factory);
        using var login = await employee.LoginAsync(user.Email, password);
        using var forbidden = await employee.Client.GetAsync("/api/users");
        Assert.Equal(HttpStatusCode.Forbidden, forbidden.StatusCode);
        using var forbiddenMutation = await employee.SendAsync(HttpMethod.Patch, $"/api/users/{_ownerId}/role",
            new UserRoleRequest { Role = SecurityRoles.Administrative });
        Assert.Equal(HttpStatusCode.Forbidden, forbiddenMutation.StatusCode);
        using var promote = await administrator.SendAsync(HttpMethod.Patch, $"/api/users/{user.Id}/role",
            new UserRoleRequest { Role = SecurityRoles.Administrator });
        Assert.Equal(HttpStatusCode.NoContent, promote.StatusCode);
        using var revoked = await employee.Client.GetAsync("/api/auth/me");
        Assert.Equal(HttpStatusCode.Unauthorized, revoked.StatusCode);
        using var renewed = await employee.LoginAsync(user.Email, password);
        using var allowed = await employee.Client.GetAsync("/api/users");
        Assert.Equal(HttpStatusCode.OK, allowed.StatusCode);
        using var demote = await administrator.SendAsync(HttpMethod.Patch, $"/api/users/{user.Id}/role",
            new UserRoleRequest { Role = SecurityRoles.Administrative });
        Assert.Equal(HttpStatusCode.NoContent, demote.StatusCode);
        using var stale = await employee.Client.GetAsync("/api/users");
        Assert.Equal(HttpStatusCode.Unauthorized, stale.StatusCode);
    }

    [SqlServerFact]
    public async Task User_creation_updates_pagination_validation_and_duplicate_email_are_enforced()
    {
        using var administrator = await AdministratorAsync();
        var password = Credential();
        var user = await CreateUserAsync(administrator, "employee@example.test", password);
        using var list = await administrator.Client.GetAsync("/api/users?page=1&pageSize=1");
        var page = await list.Content.ReadFromJsonAsync<UserPage>();
        Assert.Equal(2, page!.TotalCount);
        Assert.Single(page.Items);
        using var invalidPage = await administrator.Client.GetAsync("/api/users?pageSize=101");
        Assert.Equal(HttpStatusCode.BadRequest, invalidPage.StatusCode);
        using var duplicate = await administrator.SendAsync(HttpMethod.Post, "/api/users", new CreateUserRequest
        {
            Email = "EMPLOYEE@example.test", DisplayName = "Duplicate", Password = Credential(), Role = SecurityRoles.Administrative
        });
        Assert.Equal(HttpStatusCode.Conflict, duplicate.StatusCode);
        using var invalidRole = await administrator.SendAsync(HttpMethod.Patch, $"/api/users/{user.Id}/role", new UserRoleRequest { Role = "Owner" });
        Assert.Equal(HttpStatusCode.BadRequest, invalidRole.StatusCode);
        using var missingStatus = await administrator.SendAsync(HttpMethod.Patch, $"/api/users/{user.Id}/status", new { });
        Assert.Equal(HttpStatusCode.BadRequest, missingStatus.StatusCode);
        using var weak = await administrator.SendAsync(HttpMethod.Post, $"/api/users/{user.Id}/reset-password",
            new ResetPasswordRequest { NewPassword = new string('a', 12) });
        Assert.Equal(HttpStatusCode.BadRequest, weak.StatusCode);
        using var update = await administrator.SendAsync(HttpMethod.Put, $"/api/users/{user.Id}",
            new UpdateUserRequest { Email = "updated@example.test", DisplayName = "Updated employee" });
        Assert.Equal(HttpStatusCode.OK, update.StatusCode);
        using var get = await administrator.Client.GetAsync($"/api/users/{user.Id}");
        Assert.Equal("updated@example.test", (await get.Content.ReadFromJsonAsync<UserResponse>())!.Email);
        using var missing = await administrator.Client.GetAsync($"/api/users/{Guid.NewGuid()}");
        Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
    }

    [SqlServerFact]
    public async Task Email_update_and_admin_password_reset_revoke_sessions_without_returning_tokens()
    {
        using var administrator = await AdministratorAsync();
        var password = Credential();
        var user = await CreateUserAsync(administrator, "employee@example.test", password);
        using var employee = new BrowserSession(_factory);
        using var login = await employee.LoginAsync(user.Email, password);
        using var update = await administrator.SendAsync(HttpMethod.Put, $"/api/users/{user.Id}",
            new UpdateUserRequest { Email = "updated@example.test", DisplayName = "Updated" });
        Assert.Equal(HttpStatusCode.OK, update.StatusCode);
        using var revoked = await employee.Client.GetAsync("/api/auth/me");
        Assert.Equal(HttpStatusCode.Unauthorized, revoked.StatusCode);
        using var newLogin = await employee.LoginAsync("updated@example.test", password);
        Assert.Equal(HttpStatusCode.OK, newLogin.StatusCode);
        var replacement = Credential();
        using var reset = await administrator.SendAsync(HttpMethod.Post, $"/api/users/{user.Id}/reset-password",
            new ResetPasswordRequest { NewPassword = replacement });
        Assert.Equal(HttpStatusCode.NoContent, reset.StatusCode);
        Assert.Equal(string.Empty, await reset.Content.ReadAsStringAsync());
        using var resetRevoked = await employee.Client.GetAsync("/api/auth/me");
        Assert.Equal(HttpStatusCode.Unauthorized, resetRevoked.StatusCode);
        using var replaced = await employee.LoginAsync("updated@example.test", replacement);
        Assert.Equal(HttpStatusCode.OK, replaced.StatusCode);
    }

    [SqlServerFact]
    public async Task Last_active_administrator_cannot_be_deactivated_demoted_or_deleted()
    {
        using var administrator = await AdministratorAsync();
        using var status = await administrator.SendAsync(HttpMethod.Patch, $"/api/users/{_ownerId}/status",
            new UserStatusRequest { IsActive = false });
        using var role = await administrator.SendAsync(HttpMethod.Patch, $"/api/users/{_ownerId}/role",
            new UserRoleRequest { Role = SecurityRoles.Administrative });
        using var delete = await administrator.SendAsync(HttpMethod.Delete, $"/api/users/{_ownerId}");
        Assert.Equal(HttpStatusCode.Conflict, status.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, role.StatusCode);
        Assert.Equal(HttpStatusCode.MethodNotAllowed, delete.StatusCode);
        await using var database = _database.CreateContext();
        Assert.True((await database.Users.SingleAsync(x => x.Id == _ownerId)).IsActive);
    }

    [SqlServerFact]
    public async Task Concurrent_deactivation_preserves_at_least_one_active_administrator()
    {
        using var first = await AdministratorAsync();
        var password = Credential();
        var secondUser = await CreateUserAsync(first, "second@example.test", password, SecurityRoles.Administrator);
        using var second = new BrowserSession(_factory);
        using var login = await second.LoginAsync(secondUser.Email, password);
        var results = await Task.WhenAll(
            first.SendAsync(HttpMethod.Patch, $"/api/users/{_ownerId}/status", new UserStatusRequest { IsActive = false }),
            second.SendAsync(HttpMethod.Patch, $"/api/users/{secondUser.Id}/status", new UserStatusRequest { IsActive = false }));
        try
        {
            Assert.Equal([HttpStatusCode.NoContent, HttpStatusCode.Conflict], results.Select(x => x.StatusCode).OrderBy(x => (int)x).ToArray());
            await using var database = _database.CreateContext();
            Assert.Equal(1, await database.Users.CountAsync(x => x.IsActive));
        }
        finally { foreach (var response in results) response.Dispose(); }
    }

    [SqlServerFact]
    public async Task Role_initialization_and_bootstrap_are_idempotent_without_resetting_existing_password()
    {
        await using var before = _database.CreateContext();
        var hash = (await before.Users.AsNoTracking().SingleAsync(x => x.Id == _ownerId)).PasswordHash;
        await using var scope = _factory.Services.CreateAsyncScope();
        var initializer = scope.ServiceProvider.GetRequiredService<ISecurityInitializer>();
        Assert.True((await initializer.InitializeRolesAsync(CancellationToken.None)).Succeeded);
        Assert.True((await initializer.InitializeRolesAsync(CancellationToken.None)).Succeeded);
        var repeat = await initializer.BootstrapAdministratorAsync(new BootstrapAdministratorRequest
        {
            Email = OwnerEmail, DisplayName = "Changed", Password = Credential()
        }, CancellationToken.None);
        Assert.True(repeat.Succeeded);
        Assert.False(repeat.Value!.Created);
        await using var after = _database.CreateContext();
        Assert.Equal(2, await after.Roles.CountAsync());
        Assert.Equal(1, await after.Users.CountAsync());
        Assert.Equal(hash, (await after.Users.AsNoTracking().SingleAsync()).PasswordHash);
        using var administrator = await AdministratorAsync();
    }

    [SqlServerFact]
    public async Task Relevant_management_operations_are_audited_without_passwords_or_tokens()
    {
        using var administrator = await AdministratorAsync();
        var password = Credential();
        var user = await CreateUserAsync(administrator, "employee@example.test", password);
        using var updated = await administrator.SendAsync(HttpMethod.Put, $"/api/users/{user.Id}",
            new UpdateUserRequest { Email = user.Email, DisplayName = "Updated" });
        using var role = await administrator.SendAsync(HttpMethod.Patch, $"/api/users/{user.Id}/role",
            new UserRoleRequest { Role = SecurityRoles.Administrator });
        using var status = await administrator.SendAsync(HttpMethod.Patch, $"/api/users/{user.Id}/status", new UserStatusRequest { IsActive = false });
        var replacement = Credential();
        using var reset = await administrator.SendAsync(HttpMethod.Post, $"/api/users/{user.Id}/reset-password",
            new ResetPasswordRequest { NewPassword = replacement });
        await using var context = _database.CreateContext();
        var audit = await context.AuditLogs.Where(x => x.EntityId == user.Id).ToListAsync();
        Assert.Contains(audit, x => x.EventType == "UserCreated");
        Assert.Contains(audit, x => x.EventType == "UserUpdated");
        Assert.Contains(audit, x => x.EventType == "UserRoleChanged");
        Assert.Contains(audit, x => x.EventType == "UserDeactivated");
        Assert.Contains(audit, x => x.EventType == "UserPasswordReset");
        Assert.All(audit, x => Assert.Equal(_ownerId, x.ActorUserId));
        var serialized = JsonSerializer.Serialize(audit);
        Assert.DoesNotContain(password, serialized);
        Assert.DoesNotContain(replacement, serialized);
        Assert.DoesNotContain("token", serialized, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("passwordHash", serialized, StringComparison.OrdinalIgnoreCase);
    }

    [SqlServerFact]
    public async Task Sessions_expire_after_the_absolute_lifetime_without_sliding_renewal()
    {
        using var administrator = await AdministratorAsync();
        _factory.Clock.Advance(TimeSpan.FromMinutes(29));
        using var valid = await administrator.Client.GetAsync("/api/auth/me");
        Assert.Equal(HttpStatusCode.OK, valid.StatusCode);
        _factory.Clock.Advance(TimeSpan.FromMinutes(2));
        using var expired = await administrator.Client.GetAsync("/api/auth/me");
        Assert.Equal(HttpStatusCode.Unauthorized, expired.StatusCode);
    }

    [SqlServerFact]
    public async Task Concurrent_role_demotion_preserves_at_least_one_active_administrator()
    {
        using var first = await AdministratorAsync();
        var password = Credential();
        var secondUser = await CreateUserAsync(first, "second@example.test", password, SecurityRoles.Administrator);
        using var second = new BrowserSession(_factory);
        using var login = await second.LoginAsync(secondUser.Email, password);
        var results = await Task.WhenAll(
            first.SendAsync(HttpMethod.Patch, $"/api/users/{_ownerId}/role", new UserRoleRequest { Role = SecurityRoles.Administrative }),
            second.SendAsync(HttpMethod.Patch, $"/api/users/{secondUser.Id}/role", new UserRoleRequest { Role = SecurityRoles.Administrative }));
        try
        {
            Assert.Equal([HttpStatusCode.NoContent, HttpStatusCode.Conflict], results.Select(x => x.StatusCode).OrderBy(x => (int)x).ToArray());
            await using var context = _database.CreateContext();
            Assert.Equal(1, await (from user in context.Users
                                   join membership in context.UserRoles on user.Id equals membership.UserId
                                   join role in context.Roles on membership.RoleId equals role.Id
                                   where user.IsActive && role.NormalizedName == "ADMINISTRATOR"
                                   select user.Id).CountAsync());
        }
        finally { foreach (var response in results) response.Dispose(); }
    }

    [SqlServerFact]
    public async Task Conflicting_user_update_rolls_back_profile_changes_and_audit()
    {
        using var administrator = await AdministratorAsync();
        var user = await CreateUserAsync(administrator, "employee@example.test", Credential());
        using var response = await administrator.SendAsync(HttpMethod.Put, $"/api/users/{user.Id}",
            new UpdateUserRequest { Email = OwnerEmail, DisplayName = "Must roll back" });
        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        await using var context = _database.CreateContext();
        var stored = await context.Users.AsNoTracking().SingleAsync(x => x.Id == user.Id);
        Assert.Equal(user.Email, stored.Email);
        Assert.Equal(user.DisplayName, stored.DisplayName);
        Assert.False(await context.AuditLogs.AnyAsync(x => x.EntityId == user.Id && x.EventType == "UserUpdated"));
    }

    [SqlServerFact]
    public async Task Production_cookies_are_secure_host_only_HttpOnly_and_strict()
    {
        await using var production = new AuthenticationTestFactory(_database.ConnectionString, "Production");
        using var session = new BrowserSession(production);
        using var login = await session.LoginAsync(OwnerEmail, _ownerPassword);
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        var cookies = string.Join(";", login.Headers.GetValues("Set-Cookie"));
        Assert.Contains("__Host-SurenosTours.Session", cookies);
        Assert.Contains("secure", cookies, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("httponly", cookies, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("samesite=strict", cookies, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("domain=", cookies, StringComparison.OrdinalIgnoreCase);
    }
}
