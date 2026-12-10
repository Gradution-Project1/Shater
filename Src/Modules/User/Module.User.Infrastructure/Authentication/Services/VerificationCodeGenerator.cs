using System.Globalization;
using System.Security.Cryptography;
using System.Text;

namespace Module.User.Infrastructure.Authentication.Services;

public static class VerificationCodeGenerator
{
    public static string Generate()
    {
        var value = RandomNumberGenerator.GetInt32(100_000, 1_000_000);

        return value.ToString(CultureInfo.InvariantCulture);
    }

    public static string Hash(string code)
    {
        var codeBytes = Encoding.UTF8.GetBytes(code);
        var hashBytes = SHA256.HashData(codeBytes);

        return Convert.ToHexString(hashBytes);
    }
}
