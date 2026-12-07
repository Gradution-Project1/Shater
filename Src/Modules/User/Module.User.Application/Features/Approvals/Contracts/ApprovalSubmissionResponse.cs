namespace Module.User.Application.Features.Approvals.Contracts;

public sealed record ApprovalSubmissionResponse(
    string Message,
    string Status);
