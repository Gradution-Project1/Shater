
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Module.User.Application.Authentication;
using Module.User.Application.Authentication.Contracts;

namespace Module.User.PublicAPI;

public static class AuthEndpoints
{
    public static IEndpointRouteBuilder MapUserModule(
        this IEndpointRouteBuilder endpoints)
    {
        var authGroup = endpoints
            .MapGroup("/api/auth")
            .WithTags("Authentication");

        authGroup.MapPost("/login", LoginAsync);
        authGroup.MapPost("/refresh", RefreshAsync);
        authGroup.MapPost("/logout", LogoutAsync);

        return endpoints;
    }

    private static async Task<IResult> LoginAsync(
        LoginRequest request,
        IAuthService authService,
        HttpContext httpContext,
        CancellationToken cancellationToken)
    {
        var deviceInfo = httpContext.Request
            .Headers["User-Agent"].ToString();

        var ipAddress = httpContext.Connection
            .RemoteIpAddress?.ToString();

        var result = await authService.LoginAsync(
            request,
            deviceInfo,
            ipAddress,
            cancellationToken);

        if (result.IsFailure)
        {
            return Results.Problem(
                title: result.Error.Description,
                detail: result.Error.Code,
                statusCode: StatusCodes.Status401Unauthorized);
        }

        return Results.Ok(result.Value);
    }

    private static async Task<IResult> RefreshAsync(
        RefreshTokenRequest request,
        IAuthService authService,
        CancellationToken cancellationToken)
    {
        var result = await authService.RefreshAsync(
            request,
            cancellationToken);

        if (result.IsFailure)
        {
            return Results.Problem(
                title: result.Error.Description,
                detail: result.Error.Code,
                statusCode: StatusCodes.Status401Unauthorized);
        }

        return Results.Ok(result.Value);
    }

    private static async Task<IResult> LogoutAsync(
        RefreshTokenRequest request,
        IAuthService authService,
        CancellationToken cancellationToken)
    {
        var result = await authService.LogoutAsync(
            request,
            cancellationToken);

        if (result.IsFailure)
        {
            return Results.Problem(
                title: result.Error.Description,
                detail: result.Error.Code,
                statusCode: StatusCodes.Status401Unauthorized);
        }

        return Results.NoContent();
    }
}
