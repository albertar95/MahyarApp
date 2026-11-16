using Mahyar.Application.Identity;
using Mahyar.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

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

            services.AddScoped<IAccountGateway, AccountGateway>();

            return services;
        }
    }
}
