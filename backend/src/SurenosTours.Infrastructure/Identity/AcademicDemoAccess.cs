using Microsoft.Extensions.Configuration;
using SurenosTours.Application.Security;

namespace SurenosTours.Infrastructure.Identity;

// An intentionally public credential, supplied separately from operator/server secrets.
// Local demo mode alone NEVER enables disclosure or changes account security behavior.
public sealed class AcademicDemoAccess(IConfiguration configuration)
{
    public bool Enabled => configuration.GetValue<bool>("Demo:Enabled") && configuration.GetValue<bool>("Demo:PublicAccessEnabled");
    public string Email => Enabled ? configuration["Demo:PublicEmail"]?.Trim() ?? "" : "";
    public string Password => Enabled ? configuration["Demo:PublicPassword"] ?? "" : "";
    public bool IsShared(ApplicationUser user) => Enabled && !string.IsNullOrWhiteSpace(Email)
        && string.Equals(user.Email, Email, StringComparison.OrdinalIgnoreCase);
    public void Validate()
    {
        if (configuration.GetValue<bool>("Demo:PublicAccessEnabled") && !configuration.GetValue<bool>("Demo:Enabled"))
            throw new InvalidOperationException("Public demo access requires explicit Demo:Enabled.");
        if (Enabled && (!Email.EndsWith("@example.test", StringComparison.OrdinalIgnoreCase)
            || Password.Length is < 12 or > 128 || !Password.Any(char.IsUpper) || !Password.Any(char.IsLower)
            || !Password.Any(char.IsDigit) || !Password.Any(c => !char.IsLetterOrDigit(c))))
            throw new InvalidOperationException("Configure a synthetic example.test account and a strong, intentionally public demo password externally.");
    }
    public static SecurityFailure Protected => new(SecurityError.Forbidden, "demo_account_protected",
        "La cuenta compartida de demostración está protegida. Solicita los cambios al operador.");
}
