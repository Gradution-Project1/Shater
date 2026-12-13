using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Module.User.Application.Common.Errors;
using Module.User.Application.Common.Results;
using Module.User.Application.Features.Authentication.Contracts;
using Module.User.Application.Features.Authentication.Services;
using Module.User.PublicAPI.RateLimiting;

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
    [EnableRateLimiting(RateLimitingPolicies.VerificationEmail)]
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
    [EnableRateLimiting(RateLimitingPolicies.OtpVerification)]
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

    [HttpPost("resend-verification-otp")]
    [EnableRateLimiting(RateLimitingPolicies.VerificationEmail)]
    public async Task<IActionResult> ResendVerificationOtp(
        [FromBody] ResendVerificationOtpRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _authService.ResendVerificationOtpAsync(
            request,
            cancellationToken);

        return ToMessageResult(
            result,
            "If the email belongs to an account that is not verified, a new verification code has been sent.");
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

    [HttpPost("forgot-password")]
    [EnableRateLimiting(RateLimitingPolicies.PasswordResetEmail)]
    public async Task<IActionResult> ForgotPassword(
        [FromBody] ForgotPasswordRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _authService.ForgotPasswordAsync(
            request,
            ClientIp,
            cancellationToken);

        return ToMessageResult(
            result,
            "If the email is registered, a password reset verification code has been sent.");
    }

    [HttpPost("resend-password-reset")]
    [EnableRateLimiting(RateLimitingPolicies.PasswordResetEmail)]
    public async Task<IActionResult> ResendPasswordReset(
        [FromBody] ResendPasswordResetRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _authService.ResendPasswordResetAsync(
            request,
            ClientIp,
            cancellationToken);

        return ToMessageResult(
            result,
            "If the email is registered, a new password reset verification code has been sent.");
    }

    [HttpPost("verify-password-reset-otp")]
    [EnableRateLimiting(RateLimitingPolicies.OtpVerification)]
    public async Task<IActionResult> VerifyPasswordResetOtp(
        [FromBody] VerifyPasswordResetOtpRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _authService.VerifyPasswordResetOtpAsync(
            request,
            cancellationToken);

        return ToActionResult(result);
    }

    [HttpPost("reset-password")]
    [EnableRateLimiting(RateLimitingPolicies.OtpVerification)]
    public async Task<IActionResult> ResetPassword(
        [FromBody] ResetPasswordRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _authService.ResetPasswordAsync(
            request,
            cancellationToken);

        return ToMessageResult(result, "Password reset successfully.");
    }

    private string? UserAgent => Request.Headers["User-Agent"].ToString();

    private string? ClientIp => HttpContext.Connection.RemoteIpAddress?.ToString();

    private IActionResult ToActionResult<T>(Result<T> result)
    {
        return result.IsFailure
            ? ToErrorResult(result.Error)
            : Ok(result.Value);
    }

    private IActionResult ToMessageResult(Result<bool> result, string successMessage)
    {
        return result.IsFailure
            ? ToErrorResult(result.Error)
            : Ok(new { Message = successMessage });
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
            AuthErrors.InvalidPasswordResetOtpCode => StatusCodes.Status400BadRequest,
            AuthErrors.ExpiredPasswordResetOtpCode => StatusCodes.Status400BadRequest,
            AuthErrors.InvalidPasswordResetSessionCode => StatusCodes.Status400BadRequest,
            AuthErrors.PasswordResetFailedCode => StatusCodes.Status400BadRequest,
            AuthErrors.TooManyPasswordResetAttemptsCode => StatusCodes.Status429TooManyRequests,
            AuthErrors.PasswordResetCooldownCode => StatusCodes.Status429TooManyRequests,
            AuthErrors.VerificationEmailFailedCode => StatusCodes.Status502BadGateway,
            AuthErrors.PasswordResetEmailFailedCode => StatusCodes.Status502BadGateway,
            _ => StatusCodes.Status400BadRequest
        };

        return Problem(
            statusCode: statusCode,
            title: error.Code,
            detail: error.Description);
    }
}
