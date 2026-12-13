using System.Globalization;
using System.Security.Cryptography;
using System.Text;

namespace Module.User.Infrastructure.Authentication.Services;

public static class SecurityTokenGenerator
{
    public static string GenerateRandomToken(int byteLength = 32)
    {
        var randomBytes = RandomNumberGenerator.GetBytes(byteLength);
        return Convert.ToBase64String(randomBytes);
    }

    public static string GenerateNumericOtp()
    {
        var value = RandomNumberGenerator.GetInt32(100_000, 1_000_000);
        return value.ToString(CultureInfo.InvariantCulture);
    }

    public static string Hash(string value)
    {
        var bytes = Encoding.UTF8.GetBytes(value);
        var hashBytes = SHA256.HashData(bytes);
        return Convert.ToHexString(hashBytes);
    }

    public static string HashScoped(Guid scopeId, string value)
    {
        return Hash($"{scopeId:N}:{value}");
    }

    public static bool VerifyHash(string expectedHash, string actualHash)
    {
        var expectedBytes = Encoding.UTF8.GetBytes(expectedHash);
        var actualBytes = Encoding.UTF8.GetBytes(actualHash);

        return CryptographicOperations.FixedTimeEquals(expectedBytes, actualBytes);
    }
}
