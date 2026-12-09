namespace Module.User.Infrastructure.Email.Settings;

public class EmailSettings
{
    public const string SectionName = "EmailSettings";

    public string SmtpServer { get; set; } = string.Empty;

    public int SmtpPort { get; set; } = 587;

    public string SenderName { get; set; } = "Shater";

    public string SenderEmail { get; set; } = string.Empty;

    public string Username { get; set; } = string.Empty;

    public string Password { get; set; } = string.Empty;

    /// <summary>
    /// Lifetime of the email verification code in minutes.
    /// </summary>
    public int VerificationCodeMinutes { get; set; } = 15;
}
