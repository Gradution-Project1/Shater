using System.Security.Cryptography;
using System.Text;

namespace Module.User.Infrastructure.Authentication.Services;

public static class PasswordResetTokenGenerator
{
    public static string GenerateSessionToken()
    {
        var randomBytes = RandomNumberGenerator.GetBytes(32);
        return Convert.ToBase64String(randomBytes);
    }

    public static string Hash(string value)
    {
        var bytes = Encoding.UTF8.GetBytes(value);
        var hashBytes = SHA256.HashData(bytes);
        return Convert.ToHexString(hashBytes);
    }

    public static string HashOtp(Guid tokenId, string otp)
    {
        return Hash($"{tokenId:N}:{otp}");
    }

    public static bool VerifyHash(string expectedHash, string actualHash)
    {
        var expectedBytes = Encoding.UTF8.GetBytes(expectedHash);
        var actualBytes = Encoding.UTF8.GetBytes(actualHash);

        return CryptographicOperations.FixedTimeEquals(expectedBytes, actualBytes);
    }
}
