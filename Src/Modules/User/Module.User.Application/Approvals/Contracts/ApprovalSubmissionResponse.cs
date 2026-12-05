namespace Module.User.Application.Approvals.Contracts;

public sealed record ApprovalSubmissionResponse(
    string Message,
    string Status);
