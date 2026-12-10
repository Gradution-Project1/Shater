
namespace Module.User.Infrastructure.Authentication.Settings;

public class PasswordResetSettings
{
    public const string SectionName = "PasswordReset";

    public int TokenExpirationMinutes { get; set; } = 30;

    public string FrontendResetUrl { get; set; } = string.Empty;
}
