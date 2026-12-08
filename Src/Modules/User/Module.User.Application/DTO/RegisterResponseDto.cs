namespace Module.User.Application.DTO;

public class RegisterResponseDto
{
    public string Message { get; set; } = string.Empty;

    public string Email { get; set; } = string.Empty;

    public bool RequiresEmailVerification { get; set; } = true;
}