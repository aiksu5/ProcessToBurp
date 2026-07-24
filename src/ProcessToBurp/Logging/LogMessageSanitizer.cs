using System.Text.RegularExpressions;

namespace ProcessToBurp.Logging;

internal static class LogMessageSanitizer
{
    internal const int MaximumMessageLength = 8 * 1024;
    internal const int MaximumExceptionLength = 16 * 1024;
    private static readonly Regex AuthorizationPattern = new(
        @"(?im)(authorization\s*[:=]\s*)(?:bearer\s+)?[^\s,;]+",
        RegexOptions.CultureInvariant,
        TimeSpan.FromSeconds(1));
    private static readonly Regex BearerPattern = new(
        @"(?i)\bbearer\s+[A-Za-z0-9._~+/-]+=*",
        RegexOptions.CultureInvariant,
        TimeSpan.FromSeconds(1));
    private static readonly Regex CookiePattern = new(
        @"(?im)((?:set-cookie|cookie)\s*[:=]\s*)[^\r\n]+",
        RegexOptions.CultureInvariant,
        TimeSpan.FromSeconds(1));
    private static readonly Regex SensitiveValuePattern = new(
        """(?im)(?:"|')?(api[-_ ]?secret|secret|token|password)(?:"|')?(\s*[:=]\s*)(?:"[^"]*"|'[^']*'|[^\s,;]+)""",
        RegexOptions.CultureInvariant,
        TimeSpan.FromSeconds(1));

    internal static string Sanitize(string? value, int maximumLength)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return string.Empty;
        }

        try
        {
            var sanitized = value.Replace('\r', ' ').Replace('\n', ' ');
            sanitized = AuthorizationPattern.Replace(sanitized, "$1[REDACTED]");
            sanitized = BearerPattern.Replace(sanitized, "Bearer [REDACTED]");
            sanitized = CookiePattern.Replace(sanitized, "$1[REDACTED]");
            sanitized = SensitiveValuePattern.Replace(sanitized, "$1$2[REDACTED]");

            return sanitized.Length <= maximumLength
                ? sanitized
                : $"{sanitized[..maximumLength]} [TRUNCATED]";
        }
        catch (RegexMatchTimeoutException)
        {
            return "[Log message omitted because sanitization timed out.]";
        }
    }

    internal static string SanitizeCategory(string? category)
    {
        var sanitized = Sanitize(category, maximumLength: 128);
        return string.IsNullOrWhiteSpace(sanitized)
            ? "Application"
            : sanitized.Replace('[', '(').Replace(']', ')');
    }
}
