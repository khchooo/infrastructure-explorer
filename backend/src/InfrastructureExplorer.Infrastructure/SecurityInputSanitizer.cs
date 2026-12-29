using System.Text.RegularExpressions;

namespace InfrastructureExplorer.Infrastructure;

/// <summary>
/// Server-side input sanitization and injection defense (AC-029).
/// Rejects executable HTML/SVG payloads and dangerous URI schemes before persistence.
/// </summary>
public static partial class SecurityInputSanitizer
{
    [GeneratedRegex(@"<\s*(script|iframe|object|embed|svg|math|form|meta|link|style)\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex DangerousTagRegex();

    [GeneratedRegex(@"\bon[a-z]{2,24}\s*=", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex InlineEventHandlerRegex();

    [GeneratedRegex(@"(javascript|vbscript|data\s*:\s*text/html|file|gopher)\s*:", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex DangerousSchemeRegex();

    public static string? ValidateSafeText(string? value, string fieldName)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        if (DangerousTagRegex().IsMatch(value)
            || InlineEventHandlerRegex().IsMatch(value)
            || DangerousSchemeRegex().IsMatch(value))
        {
            return $"Field '{fieldName}' contains disallowed executable HTML, SVG, or unsafe URI syntax.";
        }

        return null;
    }

    public static string? ValidateFirstUnsafe(params (string? Value, string FieldName)[] fields)
    {
        foreach (var (value, fieldName) in fields)
        {
            var err = ValidateSafeText(value, fieldName);
            if (err is not null)
            {
                return err;
            }
        }

        return null;
    }
}
