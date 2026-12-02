using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using SurenosTours.Application.Security;
using Xunit;

namespace SurenosTours.IntegrationTests;

public sealed class SecurityPolicyTests
{
    [Theory]
    [InlineData(SecurityRoles.Administrator, SecurityPolicies.ManageUsers, true)]
    [InlineData(SecurityRoles.Administrative, SecurityPolicies.ManageUsers, false)]
    [InlineData(SecurityRoles.Administrator, SecurityPolicies.ReadAudit, true)]
    [InlineData(SecurityRoles.Administrative, SecurityPolicies.ReadAudit, false)]
    [InlineData(SecurityRoles.Administrator, SecurityPolicies.VoidFinancialMovements, true)]
    [InlineData(SecurityRoles.Administrative, SecurityPolicies.VoidFinancialMovements, false)]
    [InlineData(SecurityRoles.Administrative, SecurityPolicies.ManageOperations, true)]
    [InlineData(SecurityRoles.Administrative, SecurityPolicies.RecordFinancialMovements, true)]
    [InlineData(SecurityRoles.Administrative, SecurityPolicies.ReadReports, true)]
    [InlineData(SecurityRoles.Administrator, SecurityPolicies.ManageAdministration, true)]
    public async Task Policies_enforce_the_declared_role_permissions(string role, string policy, bool expected)
    {
        await using var factory = new WebApplicationFactory<Program>();
        using var scope = factory.Services.CreateScope();
        var principal = new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.Role, role)], "test"));
        var authorization = scope.ServiceProvider.GetRequiredService<IAuthorizationService>();
        Assert.Equal(expected, (await authorization.AuthorizeAsync(principal, null, policy)).Succeeded);
        Assert.False((await authorization.AuthorizeAsync(new ClaimsPrincipal(new ClaimsIdentity()), null, policy)).Succeeded);
    }
}
