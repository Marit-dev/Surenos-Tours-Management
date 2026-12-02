using SurenosTours.Application.Security;
using Xunit;

namespace SurenosTours.UnitTests;

public sealed class SecurityContractTests
{
    [Theory]
    [InlineData(SecurityRoles.Administrator, true)]
    [InlineData(SecurityRoles.Administrative, true)]
    [InlineData("administrator", false)]
    [InlineData("Owner", false)]
    [InlineData("", false)]
    [InlineData(null, false)]
    public void Roles_are_an_explicit_allow_list(string? role, bool expected) =>
        Assert.Equal(expected, SecurityRoles.IsSupported(role));

    [Fact]
    public void Empty_login_and_missing_status_are_rejected()
    {
        Assert.NotNull(SecurityValidation.Validate(new LoginRequest()));
        Assert.NotNull(SecurityValidation.Validate(new UserStatusRequest()));
        Assert.Null(SecurityValidation.Validate(new UserStatusRequest { IsActive = false }));
    }

    [Fact]
    public void Request_limits_reject_malformed_email_whitespace_name_and_oversized_password()
    {
        Assert.NotNull(SecurityValidation.Validate(new LoginRequest { Email = "invalid", Password = "x" }));
        Assert.NotNull(SecurityValidation.Validate(new UpdateUserRequest { Email = "user@example.test", DisplayName = " " }));
        Assert.NotNull(SecurityValidation.Validate(new ResetPasswordRequest { NewPassword = new string('x', 129) }));
    }

    [Fact]
    public void User_responses_exclude_security_secrets()
    {
        var fields = typeof(UserResponse).GetProperties().Select(x => x.Name).ToArray();
        Assert.Equal(["Id", "Email", "DisplayName", "IsActive", "Roles"], fields);
        Assert.DoesNotContain(fields, x => x.Contains("Password") || x.Contains("Stamp") || x.Contains("Token"));
    }
}
