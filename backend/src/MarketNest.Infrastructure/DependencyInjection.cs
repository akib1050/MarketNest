using MarketNest.Application;
using MarketNest.Application.Auth;
using MarketNest.Infrastructure.Identity;
using MarketNest.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace MarketNest.Infrastructure;

public static class DependencyInjection
{
    /// <param name="databaseProvider">"SqlServer" (the default, for local development and tests) or "Postgres".</param>
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, string? databaseProvider = null)
    {
        // The connection string is read when the options are first used, not here, so test hosts can override it.
        static string? ConnectionString(IServiceProvider sp) =>
            sp.GetRequiredService<IConfiguration>().GetConnectionString("Default");

        if (string.Equals(databaseProvider, "Postgres", StringComparison.OrdinalIgnoreCase))
        {
            services.AddDbContext<AppDbContext, PostgresAppDbContext>((sp, options) =>
                options.UseNpgsql(PostgresAppDbContext.NormalizeConnectionString(ConnectionString(sp)),
                    npgsql => npgsql.EnableRetryOnFailure()));
        }
        else
        {
            services.AddDbContext<AppDbContext>((sp, options) =>
                options.UseSqlServer(ConnectionString(sp)));
        }
        services.AddScoped<IAppDbContext>(sp => sp.GetRequiredService<AppDbContext>());

        services.AddOptions<JwtOptions>().BindConfiguration(JwtOptions.Section)
            .Validate(o => o.Key.Length >= 32, "Jwt:Key must be at least 32 characters.");

        services.AddIdentityCore<AppUser>(options =>
            {
                options.User.RequireUniqueEmail = true;
                options.Password.RequiredLength = 8;
                options.Password.RequireNonAlphanumeric = false;
                options.Lockout.MaxFailedAccessAttempts = 5;
                options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
            })
            .AddRoles<IdentityRole<Guid>>()
            .AddEntityFrameworkStores<AppDbContext>();

        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IIdentityService, IdentityService>();
        services.AddSingleton<IPaymentGateway, FakePaymentGateway>();
        services.AddScoped<DbSeeder>();
        return services;
    }
}
