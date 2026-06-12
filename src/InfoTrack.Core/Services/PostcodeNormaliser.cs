using System.Text.RegularExpressions;

namespace InfoTrack.Core.Services;

public static partial class PostcodeNormaliser
{
    [GeneratedRegex(@"([A-Z]{1,2}\d[A-Z\d]?)\s*(\d[A-Z]{2})$", RegexOptions.IgnoreCase)]
    private static partial Regex PostcodePattern();

    public static string? Extract(string? address)
    {
        if (string.IsNullOrWhiteSpace(address))
            return null;

        var cleaned = address
            .Replace("&nbsp;", " ")
            .Replace(" ", " ")
            .Trim()
            .TrimEnd(',');

        var match = PostcodePattern().Match(cleaned);
        if (!match.Success)
            return null;

        var outward = match.Groups[1].Value.ToUpperInvariant();
        var inward = match.Groups[2].Value.ToUpperInvariant();
        return $"{outward} {inward}";
    }
}
