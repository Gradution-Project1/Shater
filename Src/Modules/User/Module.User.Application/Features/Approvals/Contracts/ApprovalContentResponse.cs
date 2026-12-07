namespace Module.User.Application.Features.Approvals.Contracts;

public sealed record ApprovalContentResponse(
    string Id,
    string Title,
    string Description,
    IReadOnlyList<ApprovalSectionResponse> Content,
    string Version);
