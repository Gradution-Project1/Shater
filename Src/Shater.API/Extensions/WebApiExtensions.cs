using Microsoft.AspNetCore.HttpOverrides;
using Module.User.PublicAPI.Controllers;

namespace Shater.API.Extensions;

public static class WebApiExtensions
{
    public const string FrontendCorsPolicyName = "Frontend";

    public static IServiceCollection AddApiControllers(
        this IServiceCollection services)
    {
        services
            .AddControllers()
            .AddApplicationPart(typeof(AuthController).Assembly);

        return services;
    }

    public static IServiceCollection AddFrontendCors(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        // CORS for browser-based clients (Flutter Web / React). The mobile app does
        // not need it, but enabling it keeps the API usable from any frontend origin.
        // Set Cors:AllowedOrigins to restrict access later; an empty list allows all.
        var allowedOrigins = configuration
            .GetSection("Cors:AllowedOrigins")
            .Get<string[]>() ?? Array.Empty<string>();

        services.AddCors(options =>
        {
            options.AddPolicy(FrontendCorsPolicyName, policy =>
            {
                if (allowedOrigins.Length == 0)
                {
                    policy.AllowAnyOrigin();
                }
                else
                {
                    policy.WithOrigins(allowedOrigins);
                }

                policy.AllowAnyHeader().AllowAnyMethod();
            });
        });

        return services;
    }

    public static IServiceCollection AddReverseProxyHeaders(
        this IServiceCollection services)
    {
        // Honour the scheme and client IP forwarded by the IIS reverse proxy
        // (required for HTTPS detection and for audit fields such as the approval IP).
        services.Configure<ForwardedHeadersOptions>(options =>
        {
            options.ForwardedHeaders =
                ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;

            options.KnownIPNetworks.Clear();
            options.KnownProxies.Clear();
        });

        return services;
    }
}
