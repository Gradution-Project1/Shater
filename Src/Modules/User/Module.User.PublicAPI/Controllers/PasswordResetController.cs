
using Microsoft.AspNetCore.Mvc;
using Module.User.Application.Authentication.Contracts;
using Module.User.Application.Common.Results;
using IPasswordResetAuthService = Module.User.Application.Authentication.Services.IAuthService;

namespace Module.User.PublicAPI.Controllers;

[ApiController]
[Route("api/auth")]
public class PasswordResetController : ControllerBase
{
    private readonly IPasswordResetAuthService _authService;

    public PasswordResetController(IPasswordResetAuthService authService)
    {
        _authService = authService;
    }

    [HttpPost("forgot-password")]
    public async Task<IActionResult> ForgotPassword(
        [FromBody] ForgotPasswordRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _authService.ForgotPasswordAsync(
            request,
            HttpContext.Connection.RemoteIpAddress?.ToString(),
            cancellationToken);

        return HandleResult(
            result,
            "If the email is registered, password reset instructions will be sent.");
    }

    [HttpPost("reset-password")]
    public async Task<IActionResult> ResetPassword(
        [FromBody] ResetPasswordRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _authService.ResetPasswordAsync(
            request,
            cancellationToken);

        return HandleResult(result, "Password reset successfully.");
    }

    [HttpPost("resend-password-reset")]
    public async Task<IActionResult> ResendPasswordReset(
        [FromBody] ResendPasswordResetRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _authService.ResendPasswordResetAsync(
            request,
            HttpContext.Connection.RemoteIpAddress?.ToString(),
            cancellationToken);

        return HandleResult(
            result,
            "If the email is registered, password reset instructions will be sent.");
    }

    private IActionResult HandleResult(Result<bool> result, string successMessage)
    {
        if (result.IsFailure)
        {
            return BadRequest(new
            {
                Code = result.Error.Code,
                Message = result.Error.Description
            });
        }

        return Ok(new { Message = successMessage });
    }
}
