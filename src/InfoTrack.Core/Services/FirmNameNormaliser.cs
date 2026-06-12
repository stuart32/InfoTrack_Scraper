using System.Text.RegularExpressions;

namespace InfoTrack.Core.Services;

/// <summary>
/// Normalises firm names for cross-source matching.
/// Two listings from different directories that refer to the same real-world
/// firm should produce the same normalised key.
/// </summary>
public static partial class FirmNameNormaliser
{
    [GeneratedRegex(@"\b(solicitors?|llp|ltd|limited|inc|plc)\b", RegexOptions.IgnoreCase)]
    private static partial Regex LegalSuffixes();

    [GeneratedRegex(@"[^a-z0-9\s]")]
    private static partial Regex NonAlphanumeric();

    [GeneratedRegex(@"\s+")]
    private static partial Regex Whitespace();

    /// <summary>
    /// Produce a normalised key from a firm name.
    /// "Hanne & Co Solicitors LLP" and "Hanne and Co" → "hanne co"
    /// </summary>
    public static string Normalise(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
            return "";

        var result = name.ToLowerInvariant();
        // Normalise "&" → "and" before stripping punctuation
        result = result.Replace("&", "and");
        result = LegalSuffixes().Replace(result, "");
        result = NonAlphanumeric().Replace(result, " ");
        result = Whitespace().Replace(result, " ").Trim();

        return result;
    }
}
