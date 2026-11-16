using Mahyar.Application.Identity;
using Mahyar.Infrastructure.Identity;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Mahyar.Infrastructure.Tokens
{
    public static class TokenServiceCollectionExtensions
    {
        public static IServiceCollection AddMahyarTokens(this IServiceCollection services, JwtOptions options)
        {
            ArgumentNullException.ThrowIfNull(services);
            ArgumentNullException.ThrowIfNull(options);

            options.Validate();

            services.AddSingleton(options);
            services.TryAddSingleton(TimeProvider.System);
            services.AddSingleton<IAccessTokenIssuer, JwtAccessTokenIssuer>();
            services.AddScoped<IAuthenticationGateway, AuthenticationGateway>();

            return services;
        }
    }
}
