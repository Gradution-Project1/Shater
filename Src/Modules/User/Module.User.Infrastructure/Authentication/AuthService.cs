using System.Data;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Module.User.Application.Authentication;
using Module.User.Application.Authentication.Contracts;
using Module.User.Application.Common.Errors;
using Module.User.Application.Common.Results;
using Module.User.Domain.Enums;
using Module.User.Domain.Models;
using Module.User.Infrastructure.Persistence;
using UserEntity = Module.User.Domain.Models.User;

namespace Module.User.Infrastructure.Authentication;

public class AuthService : IAuthService
{
    private readonly UserManager<UserEntity> _userManager;
    private readonly UserDbContext _dbContext;
    private readonly JwtTokenGenerator _jwtTokenGenerator;
    private readonly JwtOptions _jwtOptions;

    public AuthService(
        UserManager<UserEntity> userManager,
        UserDbContext dbContext,
        JwtTokenGenerator jwtTokenGenerator,
        IOptions<JwtOptions> jwtOptions)
    {
        _userManager = userManager;
        _dbContext = dbContext;
        _jwtTokenGenerator = jwtTokenGenerator;
        _jwtOptions = jwtOptions.Value;
    }

    public async Task<Result<AuthResponse>> RegisterAsync(
        RegisterRequest request,
        string? deviceInfo,
        string? ipAddress,
        CancellationToken cancellationToken = default)
    {
        var email = request.Email.Trim();

        var existingUser = await _userManager.FindByEmailAsync(email);

        if (existingUser is not null)
        {
            return Result<AuthResponse>.Failure(AuthErrors.DuplicateEmail);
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
                return Result<AuthResponse>.Failure(AuthErrors.DuplicateEmail);
            }

            var errors = string.Join(
                " | ",
                createResult.Errors.Select(error => error.Description));

            return Result<AuthResponse>.Failure(
                AuthErrors.RegistrationFailed(errors));
        }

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

        if (!passwordIsValid || user.Status != AccountStatus.Active)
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
        if (string.IsNullOrWhiteSpace(request.RefreshToken))
        {
            return Result<AuthResponse>.Failure(AuthErrors.InvalidRefreshToken);
        }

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
            _jwtOptions.RefreshTokenDays);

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
        if (string.IsNullOrWhiteSpace(request.RefreshToken))
        {
            return Result<bool>.Failure(AuthErrors.InvalidRefreshToken);
        }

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
            _jwtOptions.RefreshTokenDays);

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
