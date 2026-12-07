using Module.User.Application.Common.Results;

namespace Module.User.Application.Common.Errors;

public static class ChildProfileErrors
{
    public const string ParentNotFoundCode = "ChildProfile.ParentNotFound";
    public const string ApprovalRequiredCode = "ChildProfile.ApprovalRequired";
    public const string LimitReachedCode = "ChildProfile.LimitReached";
    public const string NotFoundCode = "ChildProfile.NotFound";
    public const string InvalidNicknameCode = "ChildProfile.InvalidNickname";
    public const string InvalidBirthdateCode = "ChildProfile.InvalidBirthdate";
    public const string NoChangesCode = "ChildProfile.NoChanges";

    public static readonly Error ParentNotFound =
        new(ParentNotFoundCode, "The authenticated user no longer exists.");

    public static readonly Error ApprovalRequired =
        new(ApprovalRequiredCode, "Parent approval is required before creating a child profile.");

    public static readonly Error LimitReached =
        new(LimitReachedCode, "A parent can create up to 3 child profiles.");

    public static readonly Error NotFound =
        new(NotFoundCode, "Child profile was not found.");

    public static readonly Error InvalidNickname =
        new(InvalidNicknameCode, "nickname is required and cannot be empty.");

    public static readonly Error InvalidBirthdate =
        new(InvalidBirthdateCode, "birthdate is required and cannot be in the future.");

    public static readonly Error NoChanges =
        new(NoChangesCode, "At least one field (nickname or birthdate) must be provided.");
}
