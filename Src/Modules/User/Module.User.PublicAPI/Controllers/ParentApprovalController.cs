using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Module.User.Application.Approvals.Contracts;
using Module.User.Application.Approvals.Services;
using Module.User.Application.Common.Errors;
using Module.User.Application.Common.Results;
using Module.User.PublicAPI.Contracts;

namespace Module.User.PublicAPI.Controllers;

[ApiController]
[Authorize]
[Route("api/parent")]
public class ParentApprovalController : ControllerBase
{
    private readonly IParentApprovalService _parentApprovalService;

    public ParentApprovalController(IParentApprovalService parentApprovalService)
    {
        _parentApprovalService = parentApprovalService;
    }

    [HttpGet("approval-content")]
    public async Task<IActionResult> GetApprovalContent(
        CancellationToken cancellationToken)
    {
        var result = await _parentApprovalService.GetContentAsync(
            ParentId,
            cancellationToken);

        if (result.IsFailure)
        {
            return ToErrorResult(result.Error);
        }

        return Ok(new ApprovalContentEnvelope(true, result.Value!));
    }

    [HttpPost("approval")]
    public async Task<IActionResult> SubmitApproval(
        [FromBody] SubmitApprovalRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _parentApprovalService.SubmitAsync(
            ParentId,
            request,
            ClientIp,
            cancellationToken);

        if (result.IsFailure)
        {
            return ToErrorResult(result.Error);
        }

        var submission = result.Value!;

        return Ok(new ApprovalSubmissionEnvelope(
            true,
            submission.Message,
            submission.Status));
    }

    private Guid ParentId
    {
        get
        {
            var value = User.FindFirstValue(ClaimTypes.NameIdentifier);

            return Guid.TryParse(value, out var parentId)
                ? parentId
                : Guid.Empty;
        }
    }

    private string? ClientIp => HttpContext.Connection.RemoteIpAddress?.ToString();

    private IActionResult ToErrorResult(Error error)
    {
        var statusCode = error.Code switch
        {
            ApprovalErrors.ParentNotFoundCode => StatusCodes.Status401Unauthorized,
            ApprovalErrors.ContentNotFoundCode => StatusCodes.Status404NotFound,
            ApprovalErrors.InvalidContentIdCode => StatusCodes.Status422UnprocessableEntity,
            ApprovalErrors.InvalidDecisionCode => StatusCodes.Status422UnprocessableEntity,
            _ => StatusCodes.Status400BadRequest
        };

        return Problem(
            statusCode: statusCode,
            title: error.Code,
            detail: error.Description);
    }
}
