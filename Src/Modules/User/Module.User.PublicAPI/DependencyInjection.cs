using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Module.User.Infrastructure;
using Module.User.PublicAPI.RateLimiting;

namespace Module.User.PublicAPI;

public static class DependencyInjection
{
    public static IServiceCollection AddUserModule(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddUserInfrastructure(configuration);
        services.AddUserRateLimiting(configuration);

        return services;
    }
}