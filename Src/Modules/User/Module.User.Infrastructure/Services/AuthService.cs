using UserEntity = Module.User.Domain.Models.User;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Module.User.Application.Common.Errors;
using Module.User.Application.Common.Results;
using Module.User.Application.DTO;
using Module.User.Application.Interfaces.Services;
using Module.User.Domain.Enums;
using Module.User.Domain.Models;
using Module.User.Infrastructure.Settings;

namespace Module.User.Infrastructure.Services;

public class AuthService : IAuthService
{
    private readonly UserManager<UserEntity> _userManager;
    private readonly JwtSettings _jwtSettings;

    public AuthService(
        UserManager<UserEntity> userManager,
        IOptions<JwtSettings> jwtOptions)
    {
        _userManager = userManager;
        _jwtSettings = jwtOptions.Value;
    }

    public async Task<Result<RegisterResponseDto>> RegisterAsync(
        RegisterRequestDto request,
        CancellationToken cancellationToken = default)
    {
        var email = request.Email.Trim();

        var existingUser = await _userManager.FindByEmailAsync(email);

        if (existingUser is not null)
            return Result<RegisterResponseDto>.Failure(AuthErrors.DuplicateEmail);

        var user = new UserEntity
        {
            UserName = email,
            Email = email,
            FirstName = request.FirstName.Trim(),
            LastName = request.LastName.Trim(),
            Role = UserRole.Parent,
            Status = AccountStatus.pending
        };

        var result = await _userManager.CreateAsync(user, request.Password);

        if (!result.Succeeded)
        {
            if (result.Errors.Any(error =>
                    error.Code is "DuplicateEmail" or "DuplicateUserName"))
            {
                return Result<RegisterResponseDto>.Failure(AuthErrors.DuplicateEmail);
            }

            var errors = string.Join(
                " | ",
                result.Errors.Select(error => error.Description));

            return Result<RegisterResponseDto>.Failure(
                AuthErrors.RegistrationFailed(errors));
        }

        var token = GenerateAccessToken(user);

        return Result<RegisterResponseDto>.Success(new RegisterResponseDto
        {
            AccessToken = token
        });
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
}
