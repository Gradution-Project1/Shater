using Module.User.Application.Features.Authentication.Contracts;
using Module.User.Application.Common.Results;

namespace Module.User.Application.Features.Authentication.Services;

public interface IAuthService
{
    Task<Result<RegisterResponse>> RegisterAsync(
        RegisterRequest request,
        CancellationToken cancellationToken = default);

    Task<Result<AuthResponse>> VerifyEmailAsync(
        VerifyEmailRequest request,
        string? deviceInfo,
        string? ipAddress,
        CancellationToken cancellationToken = default);

    Task<Result<bool>> ResendVerificationOtpAsync(
        ResendVerificationOtpRequest request,
        CancellationToken cancellationToken = default);

    Task<Result<AuthResponse>> LoginAsync(
        LoginRequest request,
        string? deviceInfo,
        string? ipAddress,
        CancellationToken cancellationToken = default);

    Task<Result<AuthResponse>> RefreshAsync(
        RefreshTokenRequest request,
        CancellationToken cancellationToken = default);

    Task<Result<bool>> LogoutAsync(
        RefreshTokenRequest request,
        CancellationToken cancellationToken = default);

    Task<Result<bool>> ForgotPasswordAsync(
        ForgotPasswordRequest request,
        string? ipAddress,
        CancellationToken cancellationToken = default);

    Task<Result<VerifyPasswordResetOtpResponse>> VerifyPasswordResetOtpAsync(
        VerifyPasswordResetOtpRequest request,
        CancellationToken cancellationToken = default);

    Task<Result<bool>> ResetPasswordAsync(
        ResetPasswordRequest request,
        CancellationToken cancellationToken = default);

    Task<Result<bool>> ResendPasswordResetAsync(
        ResendPasswordResetRequest request,
        string? ipAddress,
        CancellationToken cancellationToken = default);
}
