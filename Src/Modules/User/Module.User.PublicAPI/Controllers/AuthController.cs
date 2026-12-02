using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Module.User.Application.Common.Errors;
using Module.User.Application.Common.Results;
using Module.User.Application.DTO;
using Module.User.Application.Interfaces.Services;

namespace Module.User.PublicAPI.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly IAuthService _authService;

    public AuthController(IAuthService authService)
    {
        _authService = authService;
    }

    [HttpPost("register")]
    public async Task<IActionResult> Register(
        [FromBody] RegisterRequestDto request,
        CancellationToken cancellationToken)
    {
        var result = await _authService.RegisterAsync(
            request,
            cancellationToken);

        if (result.IsFailure)
            return ToErrorResult(result.Error);

        return Ok(result.Value);
    }

    private IActionResult ToErrorResult(Error error)
    {
        var statusCode = error.Code == AuthErrors.DuplicateEmail.Code
            ? StatusCodes.Status409Conflict
            : StatusCodes.Status400BadRequest;

        return StatusCode(statusCode, new
        {
            code = error.Code,
            message = error.Description
        });
    }
}
