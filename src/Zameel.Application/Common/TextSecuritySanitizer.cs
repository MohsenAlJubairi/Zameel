using System.Text.RegularExpressions;

namespace Zameel.Application.Common;

public static class TextSecuritySanitizer
{
    private static readonly Regex HtmlTagRegex = new(@"<[^>]*>", RegexOptions.Compiled);

    public static string Sanitize(string? input)
    {
        if (string.IsNullOrWhiteSpace(input))
            return string.Empty;

        // Remove HTML tags completely to prevent any script or frame injection
        var stripped = HtmlTagRegex.Replace(input, string.Empty);
        return stripped.Trim();
    }
}
