using System.Globalization;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Module.User.PublicAPI.RateLimiting;

public static class RateLimitingExtensions
{
    private const string TooManyRequestsTitle = "RateLimit.TooManyRequests";
    private const string TooManyRequestsType = "https://tools.ietf.org/html/rfc9110#section-15.5.30";

    public static IServiceCollection AddUserRateLimiting(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var settings = configuration
            .GetSection(RateLimitingSettings.SectionName)
            .Get<RateLimitingSettings>() ?? new RateLimitingSettings();

        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

            options.OnRejected = async (context, cancellationToken) =>
            {
                var httpContext = context.HttpContext;
                httpContext.Response.StatusCode = StatusCodes.Status429TooManyRequests;

                var detail = "Too many requests. Please wait before trying again.";
                int? retryAfterSeconds = null;

                if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter))
                {
                    retryAfterSeconds = Math.Max(1, (int)Math.Ceiling(retryAfter.TotalSeconds));
                    httpContext.Response.Headers.RetryAfter =
                        retryAfterSeconds.Value.ToString(CultureInfo.InvariantCulture);
                    detail = $"Too many requests. Please try again in {retryAfterSeconds.Value} seconds.";
                }

                var problem = new ProblemDetails
                {
                    Type = TooManyRequestsType,
                    Title = TooManyRequestsTitle,
                    Status = StatusCodes.Status429TooManyRequests,
                    Detail = detail,
                    Instance = httpContext.Request.Path
                };

                if (retryAfterSeconds.HasValue)
                {
                    problem.Extensions["retryAfterSeconds"] = retryAfterSeconds.Value;
                }

                await httpContext.Response.WriteAsJsonAsync(
                    problem,
                    options: null,
                    contentType: "application/problem+json",
                    cancellationToken: cancellationToken);
            };

            AddFixedWindowPerIpPolicy(
                options,
                RateLimitingPolicies.PasswordResetEmail,
                settings.PasswordResetEmail);

            AddFixedWindowPerIpPolicy(
                options,
                RateLimitingPolicies.VerificationEmail,
                settings.VerificationEmail);

            AddFixedWindowPerIpPolicy(
                options,
                RateLimitingPolicies.OtpVerification,
                settings.OtpVerification);
        });

        return services;
    }

    private static void AddFixedWindowPerIpPolicy(
        RateLimiterOptions options,
        string policyName,
        FixedWindowPolicySettings policySettings)
    {
        var permitLimit = Math.Max(1, policySettings.PermitLimit);
        var window = TimeSpan.FromMinutes(Math.Max(1, policySettings.WindowMinutes));

        options.AddPolicy(policyName, httpContext =>
        {
            var clientIp = httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";
            var partitionKey = $"{policyName}:{clientIp}";

            return RateLimitPartition.GetFixedWindowLimiter(
                partitionKey,
                _ => new FixedWindowRateLimiterOptions
                {
                    PermitLimit = permitLimit,
                    Window = window,
                    QueueProcessingOrder = QueueProcessingOrder.OldestFirst,
                    QueueLimit = 0,
                    AutoReplenishment = true
                });
        });
    }
}
