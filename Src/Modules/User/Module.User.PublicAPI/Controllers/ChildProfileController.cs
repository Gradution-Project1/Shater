using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Module.User.Application.Common.Errors;
using Module.User.Application.Common.Results;
using Module.User.Application.Features.ChildProfiles;
using Module.User.PublicAPI.Contracts;
using Module.User.PublicAPI.Extensions;

namespace Module.User.PublicAPI.Controllers;

[ApiController]
[Authorize]
[Route("api/parent/children")]
public class ChildProfileController : ControllerBase
{
    private readonly IChildProfileService _childProfileService;

    public ChildProfileController(IChildProfileService childProfileService)
    {
        _childProfileService = childProfileService;
    }

    [HttpPost]
    public async Task<IActionResult> Create(
        [FromBody] CreateChildProfileRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _childProfileService.CreateAsync(
            User.GetParentId(),
            request,
            cancellationToken);

        if (result.IsFailure)
        {
            return ToErrorResult(result.Error);
        }

        return Ok(new ChildProfileEnvelope(true, result.Value!));
    }

    private IActionResult ToErrorResult(Error error)
    {
        var statusCode = error.Code switch
        {
            ChildProfileErrors.ParentNotFoundCode => StatusCodes.Status401Unauthorized,
            ChildProfileErrors.ApprovalRequiredCode => StatusCodes.Status403Forbidden,
            ChildProfileErrors.LimitReachedCode => StatusCodes.Status409Conflict,
            ChildProfileErrors.InvalidNicknameCode => StatusCodes.Status422UnprocessableEntity,
            ChildProfileErrors.InvalidBirthdateCode => StatusCodes.Status422UnprocessableEntity,
            _ => StatusCodes.Status400BadRequest
        };

        return Problem(
            statusCode: statusCode,
            title: error.Code,
            detail: error.Description);
    }
}
