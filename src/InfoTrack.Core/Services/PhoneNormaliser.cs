using System.Text.RegularExpressions;

namespace InfoTrack.Core.Services;

public static partial class PhoneNormaliser
{
    [GeneratedRegex(@"\s+")]
    private static partial Regex Whitespace();

    public static string? Normalise(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
            return null;

        var value = raw.Trim();

        if (value.StartsWith("tel:", StringComparison.OrdinalIgnoreCase))
            value = value[4..].Trim();

        value = Whitespace().Replace(value, " ").Trim();

        return value.Length == 0 ? null : value;
    }
}
