using Microsoft.AspNetCore.Identity;

namespace SurenosTours.Infrastructure.Identity;

// A random, unusable credential only for performing a comparable password hash on unknown accounts.
internal sealed class UnknownPasswordVerifier
{
    private readonly PasswordHasher<ApplicationUser> _hasher = new();
    private readonly ApplicationUser _user = new();
    private readonly string _hash;

    public UnknownPasswordVerifier() => _hash = _hasher.HashPassword(_user, Guid.NewGuid().ToString("N"));
    public void Verify(string suppliedPassword) => _hasher.VerifyHashedPassword(_user, _hash, suppliedPassword);
}
