namespace Module.User.PublicAPI.RateLimiting;

public class RateLimitingSettings
{
    public const string SectionName = "RateLimiting";

    public FixedWindowPolicySettings PasswordResetEmail { get; set; } = new()
    {
        PermitLimit = 3,
        WindowMinutes = 15
    };

    public FixedWindowPolicySettings VerificationEmail { get; set; } = new()
    {
        PermitLimit = 3,
        WindowMinutes = 15
    };

    public FixedWindowPolicySettings OtpVerification { get; set; } = new()
    {
        PermitLimit = 10,
        WindowMinutes = 15
    };
}

public class FixedWindowPolicySettings
{
    public int PermitLimit { get; set; } = 3;

    public int WindowMinutes { get; set; } = 15;
}
