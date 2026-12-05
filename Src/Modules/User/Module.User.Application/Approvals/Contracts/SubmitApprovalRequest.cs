namespace Module.User.Application.Approvals.Contracts;

public sealed record SubmitApprovalRequest(
    string? ContentId,
    string? Decision);
