using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Module.User.Application.Common.Errors;
using Module.User.Application.Common.Results;
using Module.User.Application.Features.ChildProfiles.Contracts;
using Module.User.Application.Features.ChildProfiles.Services;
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

    [HttpGet]
    public async Task<IActionResult> GetAll(CancellationToken cancellationToken)
    {
        var result = await _childProfileService.GetAllAsync(
            User.GetParentId(),
            cancellationToken);

        if (result.IsFailure)
        {
            return ToErrorResult(result.Error);
        }

        return Ok(new ChildProfileListEnvelope(true, result.Value!));
    }

    [HttpGet("{childId:guid}")]
    public async Task<IActionResult> GetById(
        Guid childId,
        CancellationToken cancellationToken)
    {
        var result = await _childProfileService.GetByIdAsync(
            User.GetParentId(),
            childId,
            cancellationToken);

        if (result.IsFailure)
        {
            return ToErrorResult(result.Error);
        }

        return Ok(new ChildProfileEnvelope(true, result.Value!));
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

    [HttpPut("{childId:guid}")]
    public async Task<IActionResult> Update(
        Guid childId,
        [FromBody] UpdateChildProfileRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _childProfileService.UpdateAsync(
            User.GetParentId(),
            childId,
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
            ChildProfileErrors.NotFoundCode => StatusCodes.Status404NotFound,
            ChildProfileErrors.InvalidNicknameCode => StatusCodes.Status422UnprocessableEntity,
            ChildProfileErrors.InvalidBirthdateCode => StatusCodes.Status422UnprocessableEntity,
            ChildProfileErrors.NoChangesCode => StatusCodes.Status422UnprocessableEntity,
            _ => StatusCodes.Status400BadRequest
        };

        return Problem(
            statusCode: statusCode,
            title: error.Code,
            detail: error.Description);
    }
}
