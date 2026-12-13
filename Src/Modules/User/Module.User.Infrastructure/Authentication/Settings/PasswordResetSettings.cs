
namespace Module.User.Infrastructure.Authentication.Settings;

public class PasswordResetSettings
{
    public const string SectionName = "PasswordReset";

    public int OtpExpirationMinutes { get; set; } = 15;

    public int ResetSessionExpirationMinutes { get; set; } = 15;

    public int MaxVerificationAttempts { get; set; } = 5;

    public int ResendCooldownSeconds { get; set; } = 60;
}
