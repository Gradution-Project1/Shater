using Module.User.Application.DTO;

namespace Module.User.Application.Interfaces.Services;

public interface IAuthService
{
    Task<RegisterResponseDto> RegisterAsync(
        RegisterRequestDto request,
        CancellationToken cancellationToken = default);

    Task<string> VerifyEmailAsync(
        string email,
        string otp,
        CancellationToken cancellationToken = default);
}