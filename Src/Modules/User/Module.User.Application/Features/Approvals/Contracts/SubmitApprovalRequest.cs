namespace Module.User.Application.Features.Approvals.Contracts;

public sealed record SubmitApprovalRequest(
    string? ContentId,
    string? Decision);
