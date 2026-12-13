using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Module.User.Application.Authentication.Contracts;
using Module.User.Application.Authentication.Services;
using Module.User.Application.Common.Errors;
using Module.User.Application.Common.Results;
using Module.User.PublicAPI.RateLimiting;

namespace Module.User.PublicAPI.Controllers;

[ApiController]
[Route("api/auth")]
public class PasswordResetController : ControllerBase
{
    private readonly IAuthService _authService;

    public PasswordResetController(IAuthService authService)
    {
        _authService = authService;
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

        if (result.IsFailure)
        {
            return ToErrorResult(result.Error);
        }

        return Ok(result.Value);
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

    private string? ClientIp => HttpContext.Connection.RemoteIpAddress?.ToString();

    private IActionResult ToMessageResult(Result<bool> result, string successMessage)
    {
        if (result.IsFailure)
        {
            return ToErrorResult(result.Error);
        }

        return Ok(new { Message = successMessage });
    }

    private IActionResult ToErrorResult(Error error)
    {
        var statusCode = error.Code switch
        {
            AuthErrors.InvalidPasswordResetOtpCode => StatusCodes.Status400BadRequest,
            AuthErrors.ExpiredPasswordResetOtpCode => StatusCodes.Status400BadRequest,
            AuthErrors.InvalidPasswordResetSessionCode => StatusCodes.Status400BadRequest,
            AuthErrors.PasswordResetFailedCode => StatusCodes.Status400BadRequest,
            AuthErrors.TooManyPasswordResetAttemptsCode => StatusCodes.Status429TooManyRequests,
            AuthErrors.PasswordResetCooldownCode => StatusCodes.Status429TooManyRequests,
            AuthErrors.PasswordResetEmailFailedCode => StatusCodes.Status502BadGateway,
            _ => StatusCodes.Status400BadRequest
        };

        return Problem(
            statusCode: statusCode,
            title: error.Code,
            detail: error.Description);
    }
}
