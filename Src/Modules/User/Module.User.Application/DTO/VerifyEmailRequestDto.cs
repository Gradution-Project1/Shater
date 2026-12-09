namespace Module.User.Application.DTO;

public class VerifyEmailRequestDto
{
    public string Email { get; set; } = string.Empty;

    public string Otp { get; set; } = string.Empty;
}