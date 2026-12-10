
using System.Data;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Module.User.Application.Authentication.Contracts;
using Module.User.Application.Authentication.Services;
using Module.User.Application.Common.Abstractions;
using Module.User.Application.Common.Errors;
using Module.User.Application.Common.Results;
using Module.User.Domain.Enums;
using Module.User.Domain.Models;
using Module.User.Infrastructure.Authentication.Settings;
using Module.User.Infrastructure.Email.Settings;
using Module.User.Infrastructure.Persistence;
using UserEntity = Module.User.Domain.Models.User;

namespace Module.User.Infrastructure.Authentication.Services;

public class AuthService : IAuthService
{
    private readonly UserManager<UserEntity> _userManager;
    private readonly UserDbContext _dbContext;
    private readonly JwtTokenGenerator _jwtTokenGenerator;
    private readonly JwtSettings _jwtSettings;
    private readonly PasswordResetSettings _passwordResetSettings;
    private readonly IEmailSender _emailSender;
    private readonly EmailSettings _emailSettings;
    private readonly ILogger<AuthService> _logger;

    public AuthService(
        UserManager<UserEntity> userManager,
        UserDbContext dbContext,
        JwtTokenGenerator jwtTokenGenerator,
        IOptions<JwtSettings> jwtOptions,
        IOptions<PasswordResetSettings> passwordResetOptions,
        IEmailSender emailSender,
        IOptions<EmailSettings> emailOptions,
        ILogger<AuthService> logger)
    {
        _userManager = userManager;
        _dbContext = dbContext;
        _jwtTokenGenerator = jwtTokenGenerator;
        _jwtSettings = jwtOptions.Value;
        _passwordResetSettings = passwordResetOptions.Value;
        _emailSender = emailSender;
        _emailSettings = emailOptions.Value;
        _logger = logger;
    }

    public async Task<Result<RegisterResponse>> RegisterAsync(
        RegisterRequest request,
        CancellationToken cancellationToken = default)
    {
        var email = request.Email.Trim();

        var existingUser = await _userManager.FindByEmailAsync(email);

        if (existingUser is not null)
        {
            return Result<RegisterResponse>.Failure(AuthErrors.DuplicateEmail);
        }

        var user = new UserEntity
        {
            UserName = email,
            Email = email,
            FirstName = request.FirstName.Trim(),
            LastName = request.LastName.Trim(),
            Role = UserRole.Parent,
            Status = AccountStatus.pending
        };

        var createResult = await _userManager.CreateAsync(
            user,
            request.Password);

        if (!createResult.Succeeded)
        {
            if (createResult.Errors.Any(error =>
                    error.Code is "DuplicateEmail" or "DuplicateUserName"))
            {
                return Result<RegisterResponse>.Failure(AuthErrors.DuplicateEmail);
            }

            var errors = string.Join(
                " | ",
                createResult.Errors.Select(error => error.Description));

            return Result<RegisterResponse>.Failure(
                AuthErrors.RegistrationFailed(errors));
        }

        var code = VerificationCodeGenerator.Generate();
        var now = DateTime.UtcNow;
        var expiresAt = now.AddMinutes(_emailSettings.VerificationCodeMinutes);

        try
        {
            await _emailSender.SendAsync(
                email,
                "Shater - Verify your email",
                BuildVerificationEmail(
                    user.FirstName,
                    code,
                    _emailSettings.VerificationCodeMinutes),
                cancellationToken);
        }
        catch (Exception exception)
        {
            _logger.LogError(
                exception,
                "Failed to send the verification email to {Email}.",
                email);

            await _userManager.DeleteAsync(user);

            return Result<RegisterResponse>.Failure(
                AuthErrors.RegistrationFailed(
                    "The verification email could not be sent. Please try again later."));
        }

        var verificationToken = new EmailVerificationToken
        {
            Id = Guid.NewGuid(),
            UserId = user.Id,
            TokenHash = VerificationCodeGenerator.Hash(code),
            ExpiresAt = expiresAt,
            CreatedAt = now
        };

        _dbContext.EmailVerificationTokens.Add(verificationToken);

        await _dbContext.SaveChangesAsync(cancellationToken);

        var response = new RegisterResponse(
            "Registration successful. Check your email for the verification code.",
            email,
            RequiresEmailVerification: true);

        return Result<RegisterResponse>.Success(response);
    }

    public async Task<Result<AuthResponse>> VerifyEmailAsync(
        VerifyEmailRequest request,
        string? deviceInfo,
        string? ipAddress,
        CancellationToken cancellationToken = default)
    {
        var email = request.Email.Trim();

        var user = await _userManager.FindByEmailAsync(email);

        if (user is null)
        {
            return Result<AuthResponse>.Failure(
                AuthErrors.InvalidVerificationCode);
        }

        if (user.Status == AccountStatus.Active)
        {
            return Result<AuthResponse>.Failure(AuthErrors.AlreadyVerified);
        }

        var codeHash = VerificationCodeGenerator.Hash(request.Otp.Trim());
        var now = DateTime.UtcNow;

        var verificationToken = await _dbContext.EmailVerificationTokens
            .Where(token =>
                token.UserId == user.Id &&
                token.TokenHash == codeHash &&
                token.VerifiedAt == null)
            .OrderByDescending(token => token.CreatedAt)
            .FirstOrDefaultAsync(cancellationToken);

        if (verificationToken is null)
        {
            return Result<AuthResponse>.Failure(
                AuthErrors.InvalidVerificationCode);
        }

        if (verificationToken.ExpiresAt <= now)
        {
            return Result<AuthResponse>.Failure(
                AuthErrors.ExpiredVerificationCode);
        }

        verificationToken.VerifiedAt = now;
        user.Status = AccountStatus.Active;

        return await IssueTokensAsync(
            user,
            deviceInfo,
            ipAddress,
            cancellationToken);
    }

    public async Task<Result<AuthResponse>> LoginAsync(
        LoginRequest request,
        string? deviceInfo,
        string? ipAddress,
        CancellationToken cancellationToken = default)
    {
        var email = request.Email.Trim();

        var user = await _userManager.FindByEmailAsync(email);

        if (user is null)
        {
            return Result<AuthResponse>.Failure(AuthErrors.InvalidCredentials);
        }

        var passwordIsValid = await _userManager.CheckPasswordAsync(
            user,
            request.Password);

        if (!passwordIsValid)
        {
            return Result<AuthResponse>.Failure(AuthErrors.InvalidCredentials);
        }

        if (user.Status == AccountStatus.pending)
        {
            return Result<AuthResponse>.Failure(AuthErrors.EmailNotVerified);
        }

        if (user.Status != AccountStatus.Active)
        {
            return Result<AuthResponse>.Failure(AuthErrors.InvalidCredentials);
        }

        return await IssueTokensAsync(
            user,
            deviceInfo,
            ipAddress,
            cancellationToken);
    }

    public async Task<Result<AuthResponse>> RefreshAsync(
        RefreshTokenRequest request,
        CancellationToken cancellationToken = default)
    {
        var tokenHash = RefreshTokenGenerator.Hash(request.RefreshToken);

        await using var transaction =
            await _dbContext.Database.BeginTransactionAsync(
                IsolationLevel.Serializable,
                cancellationToken);

        var session = await _dbContext.UserSessions
            .Include(x => x.User)
            .SingleOrDefaultAsync(
                x => x.RefreshTokenHash == tokenHash,
                cancellationToken);

        var now = DateTime.UtcNow;

        if (session is null ||
            session.RevokedAt is not null ||
            session.ExpiresAt <= now ||
            session.User.Status != AccountStatus.Active)
        {
            return Result<AuthResponse>.Failure(AuthErrors.InvalidRefreshToken);
        }

        var newRefreshToken = RefreshTokenGenerator.Generate();
        var newRefreshTokenExpiresAt = now.AddDays(
            _jwtSettings.RefreshTokenDays);

        session.RefreshTokenHash =
            RefreshTokenGenerator.Hash(newRefreshToken);
        session.ExpiresAt = newRefreshTokenExpiresAt;

        var accessToken = _jwtTokenGenerator.Generate(session.User);

        await _dbContext.SaveChangesAsync(cancellationToken);

        await transaction.CommitAsync(cancellationToken);

        var response = new AuthResponse(
            accessToken.Value,
            newRefreshToken,
            accessToken.ExpiresAt,
            newRefreshTokenExpiresAt);

        return Result<AuthResponse>.Success(response);
    }

    public async Task<Result<bool>> LogoutAsync(
        RefreshTokenRequest request,
        CancellationToken cancellationToken = default)
    {
        var tokenHash = RefreshTokenGenerator.Hash(request.RefreshToken);

        var session = await _dbContext.UserSessions
            .SingleOrDefaultAsync(
                x => x.RefreshTokenHash == tokenHash,
                cancellationToken);

        if (session is null || session.RevokedAt is not null)
        {
            return Result<bool>.Failure(AuthErrors.InvalidRefreshToken);
        }

        session.RevokedAt = DateTime.UtcNow;

        await _dbContext.SaveChangesAsync(cancellationToken);

        return Result<bool>.Success(true);
    }

    public async Task<Result<bool>> ForgotPasswordAsync(
        ForgotPasswordRequest request,
        string? ipAddress,
        CancellationToken cancellationToken = default)
    {
        return await CreatePasswordResetRequestAsync(
            request.Email,
            ipAddress,
            cancellationToken);
    }

    public async Task<Result<bool>> ResendPasswordResetAsync(
        ResendPasswordResetRequest request,
        string? ipAddress,
        CancellationToken cancellationToken = default)
    {
        return await CreatePasswordResetRequestAsync(
            request.Email,
            ipAddress,
            cancellationToken);
    }

    public async Task<Result<bool>> ResetPasswordAsync(
        ResetPasswordRequest request,
        CancellationToken cancellationToken = default)
    {
        var user = await _userManager.FindByEmailAsync(request.Email.Trim());

        if (user is null)
        {
            return Result<bool>.Failure(
                AuthErrors.InvalidPasswordResetToken);
        }

        var tokenHash = PasswordResetTokenGenerator.Hash(request.Token);

        await using var transaction =
            await _dbContext.Database.BeginTransactionAsync(
                IsolationLevel.Serializable,
                cancellationToken);

        var resetToken = await _dbContext.PasswordResetTokens
            .SingleOrDefaultAsync(
                x => x.UserId == user.Id &&
                     x.TokenHash == tokenHash &&
                     x.UsedAt == null &&
                     x.ExpiresAt > DateTime.UtcNow,
                cancellationToken);

        if (resetToken is null)
        {
            return Result<bool>.Failure(
                AuthErrors.InvalidPasswordResetToken);
        }

        var resetResult = await _userManager.ResetPasswordAsync(
            user,
            request.Token,
            request.NewPassword);

        if (!resetResult.Succeeded)
        {
            _logger.LogWarning(
                "Password reset failed for user {UserId}: {Errors}",
                user.Id,
                string.Join(" | ", resetResult.Errors.Select(x => x.Code)));

            return Result<bool>.Failure(AuthErrors.PasswordResetFailed);
        }

        var now = DateTime.UtcNow;

        resetToken.UsedAt = now;

        var otherTokens = await _dbContext.PasswordResetTokens
            .Where(x => x.UserId == user.Id &&
                        x.Id != resetToken.Id &&
                        x.UsedAt == null)
            .ToListAsync(cancellationToken);

        foreach (var token in otherTokens)
        {
            token.UsedAt = now;
        }

        var userSessions = await _dbContext.UserSessions
            .Where(x => x.UserId == user.Id && x.RevokedAt == null)
            .ToListAsync(cancellationToken);

        foreach (var session in userSessions)
        {
            session.RevokedAt = now;
        }

        await _dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return Result<bool>.Success(true);
    }

    private async Task<Result<bool>> CreatePasswordResetRequestAsync(
        string email,
        string? ipAddress,
        CancellationToken cancellationToken)
    {
        var normalizedEmail = email.Trim();

        var user = await _userManager.FindByEmailAsync(normalizedEmail);

        if (user is null)
        {
            return Result<bool>.Success(true);
        }

        var now = DateTime.UtcNow;

        var oldTokens = await _dbContext.PasswordResetTokens
            .Where(x => x.UserId == user.Id && x.UsedAt == null)
            .ToListAsync(cancellationToken);

        foreach (var oldToken in oldTokens)
        {
            oldToken.UsedAt = now;
        }

        var identityToken =
            await _userManager.GeneratePasswordResetTokenAsync(user);

        var tokenHash = PasswordResetTokenGenerator.Hash(identityToken);

        var resetToken = new PasswordResetToken
        {
            Id = Guid.NewGuid(),
            UserId = user.Id,
            TokenHash = tokenHash,
            CreatedAt = now,
            ExpiresAt = now.AddMinutes(
                _passwordResetSettings.TokenExpirationMinutes),
            IpAddress = LimitLength(ipAddress, 45)
        };

        _dbContext.PasswordResetTokens.Add(resetToken);

        await _dbContext.SaveChangesAsync(cancellationToken);

        try
        {
            if (string.IsNullOrWhiteSpace(
                    _passwordResetSettings.FrontendResetUrl))
            {
                throw new InvalidOperationException(
                    "FrontendResetUrl is not configured.");
            }

            var separator =
                _passwordResetSettings.FrontendResetUrl.Contains('?')
                    ? "&"
                    : "?";

            var resetUrl =
                $"{_passwordResetSettings.FrontendResetUrl}{separator}" +
                $"email={Uri.EscapeDataString(normalizedEmail)}" +
                $"&token={Uri.EscapeDataString(identityToken)}";

            var safeResetUrl = HtmlEncoder.Default.Encode(resetUrl);

            var htmlBody = $"""
                <h2>Password Reset</h2>
                <p>We received a request to reset your password.</p>
                <p>
                    <a href="{safeResetUrl}">Reset your password</a>
                </p>
                <p>This link expires in {_passwordResetSettings.TokenExpirationMinutes} minutes.</p>
                <p>If you did not request this, you can ignore this email.</p>
                """;

            await _emailSender.SendAsync(
                normalizedEmail,
                "Reset Your Password",
                htmlBody,
                cancellationToken);
        }
        catch (Exception exception)
        {
            resetToken.UsedAt = DateTime.UtcNow;

            await _dbContext.SaveChangesAsync(cancellationToken);

            _logger.LogError(
                exception,
                "Could not send password reset email for user {UserId}",
                user.Id);
        }

        return Result<bool>.Success(true);
    }

    private async Task<Result<AuthResponse>> IssueTokensAsync(
        UserEntity user,
        string? deviceInfo,
        string? ipAddress,
        CancellationToken cancellationToken)
    {
        var accessToken = _jwtTokenGenerator.Generate(user);
        var refreshToken = RefreshTokenGenerator.Generate();

        var now = DateTime.UtcNow;
        var refreshTokenExpiresAt = now.AddDays(
            _jwtSettings.RefreshTokenDays);

        var session = new UserSession
        {
            Id = Guid.NewGuid(),
            UserId = user.Id,
            RefreshTokenHash = RefreshTokenGenerator.Hash(refreshToken),
            DeviceInfo = LimitLength(deviceInfo, 500),
            IpAddress = LimitLength(ipAddress, 45),
            CreatedAt = now,
            ExpiresAt = refreshTokenExpiresAt
        };

        _dbContext.UserSessions.Add(session);

        await _dbContext.SaveChangesAsync(cancellationToken);

        var response = new AuthResponse(
            accessToken.Value,
            refreshToken,
            accessToken.ExpiresAt,
            refreshTokenExpiresAt);

        return Result<AuthResponse>.Success(response);
    }

    private static string BuildVerificationEmail(
        string firstName,
        string code,
        int lifetimeMinutes)
    {
        var name = string.IsNullOrWhiteSpace(firstName) ? "there" : firstName;

        var safeName = HtmlEncoder.Default.Encode(name);

        return $"""
            <div style="font-family:Segoe UI,Arial,sans-serif;max-width:480px;margin:0 auto;padding:24px;color:#1f2937">
              <h2 style="color:#0f766e;margin:0 0 16px">Shater</h2>
              <p>Hi {safeName},</p>
              <p>Use the code below to verify your email address and activate your account:</p>
              <p style="font-size:32px;font-weight:700;letter-spacing:8px;text-align:center;background:#f0fdfa;color:#0f766e;padding:16px;border-radius:8px;margin:24px 0">{code}</p>
              <p>The code expires in {lifetimeMinutes} minutes.</p>
              <p>If you did not create a Shater account, you can ignore this message.</p>
            </div>
            """;
    }

    private static string? LimitLength(string? value, int maxLength)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        return value.Length <= maxLength
            ? value
            : value[..maxLength];
    }
}
