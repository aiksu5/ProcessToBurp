using System.Security.Cryptography;

namespace ProcessToBurp.Configuration;

/// <summary>
/// Generates high-entropy URL-safe secrets for local Mihomo controller sessions.
/// </summary>
public static class SecretGenerator
{
    /// <summary>
    /// Generates a 256-bit Base64Url-encoded secret.
    /// </summary>
    /// <returns>A non-empty random secret suitable for the Mihomo controller API.</returns>
    public static string Generate()
    {
        var bytes = RandomNumberGenerator.GetBytes(32);
        return Convert.ToBase64String(bytes)
            .TrimEnd('=')
            .Replace('+', '-')
            .Replace('/', '_');
    }
}
