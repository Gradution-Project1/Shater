using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Module.User.Infrastructure;

namespace Module.User.PublicAPI;

public static class DependencyInjection
{
    public static IServiceCollection AddUserModule(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddUserInfrastructure(configuration);

        return services;
    }
}