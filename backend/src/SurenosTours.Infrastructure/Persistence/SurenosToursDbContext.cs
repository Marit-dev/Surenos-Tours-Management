using Microsoft.EntityFrameworkCore;

namespace SurenosTours.Infrastructure.Persistence;

// No model or database initialization until the domain is defined.
public sealed class SurenosToursDbContext(DbContextOptions<SurenosToursDbContext> options)
    : DbContext(options);

