using System.Text.RegularExpressions;

namespace iPOS.Shared.Services;

public static partial class UkPostcodeValidator
{
    [GeneratedRegex(@"^([A-Z]{1,2}\d[A-Z\d]?)\s*(\d[A-Z]{2})$", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
    private static partial Regex PostcodeRegex();

    public static bool IsValid(string? postcode)
    {
        if (string.IsNullOrWhiteSpace(postcode)) return false;
        return PostcodeRegex().IsMatch(postcode.Trim());
    }

    public static string Normalize(string? postcode)
    {
        if (string.IsNullOrWhiteSpace(postcode)) return string.Empty;
        var cleaned = postcode.Trim().ToUpperInvariant();
        var match = PostcodeRegex().Match(cleaned);
        return match.Success
            ? $"{match.Groups[1].Value} {match.Groups[2].Value}"
            : cleaned;
    }
}
