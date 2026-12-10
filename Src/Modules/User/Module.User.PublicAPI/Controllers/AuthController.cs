using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Module.User.Application.Authentication.Contracts;
using Module.User.Application.Authentication.Services;
using Module.User.Application.Common.Errors;
using Module.User.Application.Common.Results;

namespace Module.User.PublicAPI.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController : ControllerBase
{
    private readonly IAuthService _authService;

    public AuthController(IAuthService authService)
    {
        _authService = authService;
    }

    [HttpPost("register")]
    public async Task<IActionResult> Register(
        [FromBody] RegisterRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _authService.RegisterAsync(
            request,
            cancellationToken);

        if (result.IsFailure)
            return ToErrorResult(result.Error);

        return StatusCode(
            StatusCodes.Status201Created,
            result.Value);
    }

    [HttpPost("verify-email")]
    public async Task<IActionResult> VerifyEmail(
        [FromBody] VerifyEmailRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _authService.VerifyEmailAsync(
            request,
            UserAgent,
            ClientIp,
            cancellationToken);

        return ToActionResult(result);
    }

    [HttpPost("login")]
    public async Task<IActionResult> Login(
        [FromBody] LoginRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _authService.LoginAsync(
            request,
            UserAgent,
            ClientIp,
            cancellationToken);

        return ToActionResult(result);
    }

    [HttpPost("refresh")]
    public async Task<IActionResult> Refresh(
        [FromBody] RefreshTokenRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _authService.RefreshAsync(
            request,
            cancellationToken);

        return ToActionResult(result);
    }

    [HttpPost("logout")]
    public async Task<IActionResult> Logout(
        [FromBody] RefreshTokenRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _authService.LogoutAsync(
            request,
            cancellationToken);

        if (result.IsFailure)
            return ToErrorResult(result.Error);

        return NoContent();
    }

    private string? UserAgent => Request.Headers["User-Agent"].ToString();

    private string? ClientIp => HttpContext.Connection.RemoteIpAddress?.ToString();

    private IActionResult ToActionResult<T>(Result<T> result)
    {
        return result.IsFailure
            ? ToErrorResult(result.Error)
            : Ok(result.Value);
    }

    private IActionResult ToErrorResult(Error error)
    {
        var statusCode = error.Code switch
        {
            AuthErrors.DuplicateEmailCode => StatusCodes.Status409Conflict,
            AuthErrors.AlreadyVerifiedCode => StatusCodes.Status409Conflict,
            AuthErrors.InvalidCredentialsCode => StatusCodes.Status401Unauthorized,
            AuthErrors.InvalidRefreshTokenCode => StatusCodes.Status401Unauthorized,
            AuthErrors.EmailNotVerifiedCode => StatusCodes.Status403Forbidden,
            AuthErrors.InvalidVerificationCodeCode => StatusCodes.Status400BadRequest,
            AuthErrors.ExpiredVerificationCodeCode => StatusCodes.Status400BadRequest,
            _ => StatusCodes.Status400BadRequest
        };

        return Problem(
            statusCode: statusCode,
            title: error.Code,
            detail: error.Description);
    }
}
