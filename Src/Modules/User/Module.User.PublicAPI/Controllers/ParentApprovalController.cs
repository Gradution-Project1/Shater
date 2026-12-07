using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Module.User.Application.Common.Errors;
using Module.User.Application.Common.Results;
using Module.User.Application.Features.Approvals.Contracts;
using Module.User.Application.Features.Approvals.Services;
using Module.User.PublicAPI.Contracts;
using Module.User.PublicAPI.Extensions;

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
            User.GetParentId(),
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
            User.GetParentId(),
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
