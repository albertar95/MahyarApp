using Mahyar.Application.Common;
using Mahyar.Application.Identity;
using Mahyar.Application.QuranContent;
using Mahyar.Domain.Reading.Services;
using Mahyar.Persistence.Identity;
using Mahyar.Persistence.QuranContent;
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
            services.AddScoped<ISurahRepository, SurahRepository>();
            services.AddScoped<IQuranImportLog, QuranImportLog>();
            services.AddScoped<IQuranReadQueries, QuranReadQueries>();
            services.AddScoped<IQuranStructure, QuranStructure>();

            return services;
        }
    }
}
