namespace Shater.API.Extensions;

public static class ApplicationBuilderExtensions
{
    public static WebApplication UseShaterPipeline(this WebApplication app)
    {
        // Must run before anything that inspects the request scheme or client IP.
        app.UseForwardedHeaders();

        // Swagger is enabled in every environment so the deployed API can be explored
        // during the course demo (the public URL is documented in docs/deployment).
        app.UseSwagger();
        app.UseSwaggerUI();

        // Allow browser clients (Flutter Web / React) to call the API.
        app.UseCors(WebApiExtensions.FrontendCorsPolicyName);

        // Enforce per-endpoint rate limits (runs after ForwardedHeaders so client IP is accurate).
        app.UseRateLimiter();

        // Authentication and Authorization
        app.UseAuthentication();
        app.UseAuthorization();

        // Map endpoints
        app.MapControllers();
        app.MapGet("/", () => "Shater API is running");

        return app;
    }
}
