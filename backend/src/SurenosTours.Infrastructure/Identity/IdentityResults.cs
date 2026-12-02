using Microsoft.AspNetCore.Identity;
using SurenosTours.Application.Security;

namespace SurenosTours.Infrastructure.Identity;

internal static class IdentityResults
{
    public static SecurityFailure InvalidCredentials => new(SecurityError.InvalidCredentials,
        "invalid_credentials", "No se pudo iniciar sesión con las credenciales proporcionadas.");
    public static SecurityFailure NotFound => new(SecurityError.NotFound, "user_not_found", "No se encontró el usuario.");
    public static SecurityFailure Forbidden => new(SecurityError.Forbidden, "forbidden", "Operación no permitida.");
    public static SecurityFailure LastAdministrator => new(SecurityError.LastAdministrator,
        "last_administrator", "Debe permanecer al menos un administrador activo.");
    public static SecurityFailure InvalidRole => new(SecurityError.Validation, "invalid_role", "El rol indicado no está permitido.");

    public static SecurityFailure Failure(IdentityResult result)
    {
        var codes = result.Errors.Select(x => x.Code).Distinct().ToArray();
        var conflict = codes.Any(x => x is "DuplicateEmail" or "DuplicateUserName" or "ConcurrencyFailure" or "DuplicateRoleName");
        // Return stable codes, without echoing passwords, emails, tokens or Identity error descriptions.
        return new(conflict ? SecurityError.Conflict : SecurityError.Validation,
            conflict ? "security_conflict" : "identity_validation_failed",
            conflict ? "La operación entra en conflicto con el estado actual." : "No se pudo validar la operación.",
            new Dictionary<string, string[]> { ["identity"] = codes });
    }
}
