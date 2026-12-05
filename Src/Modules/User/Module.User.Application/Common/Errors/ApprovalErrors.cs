using Module.User.Application.Common.Results;

namespace Module.User.Application.Common.Errors;

public static class ApprovalErrors
{
    public const string ParentNotFoundCode = "Approval.ParentNotFound";
    public const string ContentNotFoundCode = "Approval.ContentNotFound";
    public const string InvalidContentIdCode = "Approval.InvalidContentId";
    public const string InvalidDecisionCode = "Approval.InvalidDecision";

    public static readonly Error ParentNotFound =
        new(ParentNotFoundCode, "The authenticated user no longer exists.");

    public static readonly Error ContentNotFound =
        new(ContentNotFoundCode, "Approval content was not found.");

    public static readonly Error InvalidContentId =
        new(InvalidContentIdCode, "contentId is required and must be a valid identifier.");

    public static readonly Error InvalidDecision =
        new(InvalidDecisionCode, "decision must be either 'approved' or 'rejected'.");
}
