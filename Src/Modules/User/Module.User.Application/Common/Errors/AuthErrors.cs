using Module.User.Application.Common.Results;

namespace Module.User.Application.Common.Errors;

public static class AuthErrors
{
    public static readonly Error DuplicateEmail =
        new("Auth.DuplicateEmail", "Email is already registered.");

    public static Error RegistrationFailed(string description) =>
        new("Auth.RegistrationFailed", description);
}
