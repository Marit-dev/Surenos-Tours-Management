using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using SurenosTours.Infrastructure.Persistence;
using SurenosTours.Infrastructure.Identity;
using SurenosTours.Application.Security;
using SurenosTours.Application.Administration;
using SurenosTours.Infrastructure.Administration;

namespace SurenosTours.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services, IConfiguration configuration)
    {
        services.AddDbContext<ApplicationDbContext>(options =>
        {
            var connectionString = configuration.GetConnectionString("DefaultConnection");
            if (string.IsNullOrWhiteSpace(connectionString))
            {
                throw new InvalidOperationException(
                    "Configure ConnectionStrings:DefaultConnection before using persistence.");
            }

            options.UseSqlServer(connectionString);
        });

        services.AddIdentityCore<ApplicationUser>(options =>
            {
                options.User.RequireUniqueEmail = true;
                options.Password.RequiredLength = 12;
                options.Password.RequiredUniqueChars = 4;
                options.Password.RequireUppercase = true;
                options.Password.RequireLowercase = true;
                options.Password.RequireDigit = true;
                options.Password.RequireNonAlphanumeric = true;
                options.Lockout.AllowedForNewUsers = true;
                options.Lockout.MaxFailedAccessAttempts = 5;
                options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
            })
            .AddRoles<IdentityRole<Guid>>()
            .AddEntityFrameworkStores<ApplicationDbContext>()
            .AddSignInManager()
            .AddDefaultTokenProviders();
        services.Configure<DataProtectionTokenProviderOptions>(options => options.TokenLifespan = TimeSpan.FromMinutes(15));
        services.AddHttpContextAccessor();
        services.AddScoped(typeof(ICatalogRepository<>), typeof(CatalogRepository<>));
        services.AddScoped<SurenosTours.Application.Transport.IServiceRepository, SurenosTours.Infrastructure.Transport.ServiceRepository>();
        services.AddScoped<SurenosTours.Application.Finance.IFinancialRepository, SurenosTours.Infrastructure.Finance.FinancialRepository>();
        services.AddScoped<SurenosTours.Application.Reporting.IReportingRepository, SurenosTours.Infrastructure.Reporting.ReportingRepository>();
        services.AddScoped<SecurityTransactions>();
        services.AddSingleton<UnknownPasswordVerifier>();
        services.AddSingleton<AcademicDemoAccess>();
        services.AddScoped<IdentitySecurityService>();
        services.AddScoped<IAccountAccess>(provider => provider.GetRequiredService<IdentitySecurityService>());
        services.AddScoped<IUserAdministration>(provider => provider.GetRequiredService<IdentitySecurityService>());
        services.AddScoped<ISecurityInitializer, SecurityInitializer>();

        return services;
    }
}

