using Module.User.Application.Features.Approvals.Contracts;

namespace Module.User.PublicAPI.Contracts;

public sealed record ApprovalContentEnvelope(
    bool Success,
    ApprovalContentResponse Data);

public sealed record ApprovalSubmissionEnvelope(
    bool Success,
    string Message,
    string Status);
