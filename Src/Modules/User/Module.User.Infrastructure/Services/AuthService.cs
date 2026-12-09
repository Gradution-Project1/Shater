
using UserEntity = Module.User.Domain.Models.User;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Module.User.Application.DTO;
using Module.User.Application.Interfaces.Services;
using Module.User.Domain.Enums;
using Module.User.Infrastructure.Settings;
using System.Security.Cryptography;
using Module.User.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Module.User.Domain.Models;

namespace Module.User.Infrastructure.Services;

public class AuthService : IAuthService
{
    private readonly UserManager<UserEntity> _userManager;
    private readonly JwtSettings _jwtSettings;
    private readonly IEmailService _emailService;
    private readonly UserDbContext _dbContext;

public AuthService(
    UserManager<UserEntity> userManager,
    IOptions<JwtSettings> jwtOptions,
    IEmailService emailService,
    UserDbContext dbContext)
{
    _userManager = userManager;
    _jwtSettings = jwtOptions.Value;
    _emailService = emailService;
    _dbContext = dbContext;
}
   public async Task<RegisterResponseDto> RegisterAsync(
    RegisterRequestDto request,
    CancellationToken cancellationToken = default)
{
    var existingUser = await _userManager.FindByEmailAsync(request.Email);

    if (existingUser is not null)
        throw new InvalidOperationException("Email is already registered.");

    var user = new UserEntity
    {
        UserName = request.Email,
        Email = request.Email,
        FirstName = request.FirstName,
        LastName = request.LastName,
        Role = UserRole.Parent,
        Status = AccountStatus.pending
    };

    var result = await _userManager.CreateAsync(user, request.Password);

    if (!result.Succeeded)
    {
        var errors = string.Join(
            " | ",
            result.Errors.Select(error => error.Description));

        throw new InvalidOperationException(errors);
    }

    var otp = RandomNumberGenerator.GetInt32(0, 1_000_000)
        .ToString("D6");

    var otpHash = Convert.ToHexString(
        SHA256.HashData(
            System.Text.Encoding.UTF8.GetBytes(otp)));

    var oldTokens = await _dbContext.EmailVerificationTokens
        .Where(x => x.UserId == user.Id && x.VerifiedAt == null)
        .ToListAsync(cancellationToken);

    _dbContext.EmailVerificationTokens.RemoveRange(oldTokens);

    var verificationToken = new EmailVerificationToken
    {
        Id = Guid.NewGuid(),
        UserId = user.Id,
        TokenHash = otpHash,
        ExpiresAt = DateTime.UtcNow.AddMinutes(5),
        CreatedAt = DateTime.UtcNow
    };

    await _dbContext.EmailVerificationTokens.AddAsync(
        verificationToken,
        cancellationToken);

    await _dbContext.SaveChangesAsync(cancellationToken);

    var emailBody = $"""
        <div style="font-family: Arial; padding: 20px;">
            <h2>Welcome to Shater!</h2>
            <p>Hello {System.Net.WebUtility.HtmlEncode(user.FirstName)},</p>
            <p>Your email verification code is:</p>
            <h1 style="letter-spacing: 8px; color: #2563eb;">
                {otp}
            </h1>
            <p>This code expires in 5 minutes.</p>
            <p>If you did not create this account, please ignore this email.</p>
        </div>
        """;

    await _emailService.SendEmailAsync(
        user.Email!,
        "Your Shater Verification Code",
        emailBody,
        cancellationToken);

    return new RegisterResponseDto
    {
        Message = "Account created successfully. Please check your email for the OTP.",
        Email = user.Email!,
        RequiresEmailVerification = true
    };
}

    private string GenerateAccessToken(UserEntity user)
    {
        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
            new(JwtRegisteredClaimNames.Email, user.Email ?? string.Empty),
            new(ClaimTypes.Role, user.Role.ToString())
        };

        var key = new SymmetricSecurityKey(
            Encoding.UTF8.GetBytes(_jwtSettings.SecretKey));

        var credentials = new SigningCredentials(
            key,
            SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            issuer: _jwtSettings.Issuer,
            audience: _jwtSettings.Audience,
            claims: claims,
            expires: DateTime.UtcNow.AddMinutes(_jwtSettings.ExpiryInMinutes),
            signingCredentials: credentials);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
public async Task ConfirmEmailAsync(
    Guid userId,
    string token,
    CancellationToken cancellationToken = default)
{
    var user = await _userManager.FindByIdAsync(userId.ToString());

    if (user is null)
        throw new InvalidOperationException("User not found.");

    if (user.EmailConfirmed)
        throw new InvalidOperationException("Email is already confirmed.");

    var result = await _userManager.ConfirmEmailAsync(user, token);

    if (!result.Succeeded)
    {
        var errors = string.Join(
            " | ",
            result.Errors.Select(error => error.Description));

        throw new InvalidOperationException(errors);
    }

    user.Status = AccountStatus.Active;

    var updateResult = await _userManager.UpdateAsync(user);

    if (!updateResult.Succeeded)
    {
        var errors = string.Join(
            " | ",
            updateResult.Errors.Select(error => error.Description));

        throw new InvalidOperationException(errors);
    }
}
public async Task<string> VerifyEmailAsync(
    string email,
    string otp,
    CancellationToken cancellationToken = default)
{
    var user = await _userManager.FindByEmailAsync(email);

    if (user is null)
        throw new InvalidOperationException("User not found.");

    if (user.EmailConfirmed || user.Status == AccountStatus.Active)
        throw new InvalidOperationException("Email is already verified.");

    if (string.IsNullOrWhiteSpace(otp) ||
        otp.Length != 6 ||
        !otp.All(char.IsDigit))
    {
        throw new InvalidOperationException("Invalid verification code.");
    }

    var verificationToken = await _dbContext.EmailVerificationTokens
        .Where(x => x.UserId == user.Id && x.VerifiedAt == null)
        .OrderByDescending(x => x.CreatedAt)
        .FirstOrDefaultAsync(cancellationToken);

    if (verificationToken is null)
        throw new InvalidOperationException("Verification code not found.");

    if (verificationToken.ExpiresAt <= DateTime.UtcNow)
        throw new InvalidOperationException("Verification code has expired.");

    var providedHash = SHA256.HashData(
        System.Text.Encoding.UTF8.GetBytes(otp));

    var storedHash = Convert.FromHexString(
        verificationToken.TokenHash);

    if (!CryptographicOperations.FixedTimeEquals(
        providedHash,
        storedHash))
    {
        throw new InvalidOperationException("Invalid verification code.");
    }

    user.EmailConfirmed = true;
    user.Status = AccountStatus.Active;

    verificationToken.VerifiedAt = DateTime.UtcNow;

    var updateResult = await _userManager.UpdateAsync(user);

    if (!updateResult.Succeeded)
    {
        var errors = string.Join(
            " | ",
            updateResult.Errors.Select(error => error.Description));

        throw new InvalidOperationException(errors);
    }

    await _dbContext.SaveChangesAsync(cancellationToken);

    return GenerateAccessToken(user);
}
}
