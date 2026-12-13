using Mahyar.Application.Identity;
using Mahyar.Application.Identity.PersonalData;
using Mahyar.Application.Identity.Tokens;
using Mahyar.Infrastructure.Identity;
using Mahyar.Infrastructure.Identity.RefreshTokens;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Mahyar.Infrastructure
{
    public static class DependencyInjection
    {
        public static IServiceCollection AddMahyarInfrastructure(this IServiceCollection services, string connectionString)
        {
            services.AddDbContext<MahyarIdentityDbContext>(options =>
                options.UseSqlServer(
                    connectionString,
                    sql => sql.MigrationsHistoryTable("__EFMigrationsHistory", "auth")));

            services.AddIdentityCore<MahyarAccount>(options =>
                {
                    options.Password.RequiredLength = 10;
                    options.Password.RequireDigit = false;
                    options.Password.RequireLowercase = false;
                    options.Password.RequireUppercase = false;
                    options.Password.RequireNonAlphanumeric = false;
                    options.Password.RequiredUniqueChars = 1;

                    options.Lockout.MaxFailedAccessAttempts = 5;
                    options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
                    options.Lockout.AllowedForNewUsers = true;

                    options.User.RequireUniqueEmail = true;
                })
                .AddRoles<IdentityRole<Guid>>()
                .AddEntityFrameworkStores<MahyarIdentityDbContext>();

            services.AddScoped<IPasswordValidator<MahyarAccount>>(_ => new CommonPasswordValidator());

            services.AddScoped<IAccountGateway, AccountGateway>();
            services.AddScoped<IAccountDataReader, AccountDataReader>();

            // refresh tokens (ADR-002 point 5, F53, F55)
            services.TryAddSingleton(TimeProvider.System);
            services.TryAddSingleton(new RefreshTokenOptions());
            services.AddScoped<IRefreshTokenService, RefreshTokenService>();

            return services;
        }
    }
}
