using Mahyar.Application.Common;
using Mahyar.Application.Identity;
using Mahyar.Persistence.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Mahyar.Persistence
{
    public static class DependencyInjection
    {
        public static IServiceCollection AddMahyarPersistence(this IServiceCollection services, string connectionString)
        {
            services.AddDbContext<MahyarDbContext>(options => options.UseSqlServer(connectionString));
            services.AddScoped<IUnitOfWork, UnitOfWork>();
            services.AddScoped<IUserRepository, UserRepository>();

            return services;
        }
    }
}
