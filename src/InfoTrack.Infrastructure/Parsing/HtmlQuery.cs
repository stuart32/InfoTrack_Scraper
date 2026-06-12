using System.Text.RegularExpressions;
using System.Web;

namespace InfoTrack.Infrastructure.Parsing;

/// <summary>
/// Lightweight HTML query utility — a hand-rolled alternative to AngleSharp/HtmlAgilityPack.
/// Operates on string slices for performance; no DOM tree construction.
/// Use <see cref="HtmlSlice"/> for chainable queries.
/// </summary>
public static partial class HtmlQuery
{
    private static readonly HashSet<string> VoidElements = new(StringComparer.OrdinalIgnoreCase)
    {
        "area", "base", "br", "col", "embed", "hr", "img", "input",
        "link", "meta", "param", "source", "track", "wbr"
    };

    [GeneratedRegex(@"<[^>]+>")]
    private static partial Regex TagStripper();

    [GeneratedRegex(@"\s+")]
    private static partial Regex WhitespaceNormaliser();

    /// <summary>
    /// Find all elements matching a tag name and optional CSS class.
    /// Class matching is token-based: class="foo bar" matches className "foo".
    /// </summary>
    public static List<HtmlSlice> FindAll(string html, string tag, string? className = null)
    {
        var results = new List<HtmlSlice>();
        var pos = 0;
        var openPattern = $"<{tag}";

        while (pos < html.Length)
        {
            var tagStart = FindTagOpen(html, openPattern, pos);
            if (tagStart == -1) break;

            var tagEnd = html.IndexOf('>', tagStart);
            if (tagEnd == -1) break;

            var openingTag = html[tagStart..(tagEnd + 1)];

            if (className != null && !HasClass(openingTag, className))
            {
                pos = tagEnd + 1;
                continue;
            }

            // Self-closing or void element
            if (openingTag.EndsWith("/>") || VoidElements.Contains(tag))
            {
                results.Add(new HtmlSlice(openingTag, "", tagStart, tagEnd + 1));
                pos = tagEnd + 1;
                continue;
            }

            var closeEnd = FindMatchingClose(html, tag, tagStart);
            if (closeEnd == -1)
            {
                pos = tagEnd + 1;
                continue;
            }

            var closeTagLen = $"</{tag}>".Length;
            var innerStart = tagEnd + 1;
            var innerEnd = closeEnd - closeTagLen;

            var outerHtml = html[tagStart..closeEnd];
            var innerHtml = innerEnd > innerStart ? html[innerStart..innerEnd] : "";
            results.Add(new HtmlSlice(outerHtml, innerHtml, tagStart, closeEnd));

            pos = closeEnd;
        }

        return results;
    }

    /// <summary>Find the first element matching a tag and optional class.</summary>
    public static HtmlSlice? FindFirst(string html, string tag, string? className = null)
    {
        var all = FindAll(html, tag, className);
        return all.Count > 0 ? all[0] : null;
    }

    /// <summary>
    /// Extract an attribute value from an HTML opening tag string.
    /// Handles both quoted (href="...") and unquoted attributes.
    /// </summary>
    public static string? GetAttribute(string html, string attributeName)
    {
        // Find the opening tag portion
        var tagEnd = html.IndexOf('>');
        var searchIn = tagEnd > 0 ? html[..tagEnd] : html;

        // Try: attr="value" or attr='value'
        var patterns = new[]
        {
            $"{attributeName}=\"",
            $"{attributeName}='",
            $"{attributeName}="
        };

        foreach (var pattern in patterns)
        {
            var idx = searchIn.IndexOf(pattern, StringComparison.OrdinalIgnoreCase);
            if (idx == -1) continue;

            var valueStart = idx + pattern.Length;
            var quote = pattern[^1];
            var valueEnd = html.IndexOf(quote, valueStart);
            if (valueEnd == -1) continue;

            return HttpUtility.HtmlDecode(html[valueStart..valueEnd]);
        }

        return null;
    }

    /// <summary>
    /// Strip all HTML tags, decode entities, and normalise whitespace.
    /// Returns clean readable text.
    /// </summary>
    public static string GetText(string html)
    {
        if (string.IsNullOrEmpty(html)) return "";

        var decoded = HttpUtility.HtmlDecode(html);
        decoded = decoded.Replace("&nbsp;", " ").Replace(" ", " ");
        decoded = TagStripper().Replace(decoded, " ");
        decoded = WhitespaceNormaliser().Replace(decoded, " ");
        return decoded.Trim();
    }

    /// <summary>
    /// Get only the direct text content before the first child element.
    /// Useful for extracting text like a firm name from a span that also
    /// contains nested child elements (badges, review stars, etc.).
    /// </summary>
    public static string GetDirectText(string html)
    {
        if (string.IsNullOrEmpty(html)) return "";

        // Find the first child element opening tag
        var firstChild = html.IndexOf('<');
        var text = firstChild >= 0 ? html[..firstChild] : html;

        return GetText(text);
    }

    /// <summary>
    /// Count non-overlapping occurrences of a substring.
    /// </summary>
    public static int Count(string html, string pattern)
    {
        var count = 0;
        var pos = 0;
        while ((pos = html.IndexOf(pattern, pos, StringComparison.Ordinal)) != -1)
        {
            count++;
            pos += pattern.Length;
        }
        return count;
    }

    /// <summary>
    /// Find the position immediately after the matching close tag for an element,
    /// using depth-counted tracking to handle nested tags of the same type.
    /// Returns -1 if no matching close tag is found.
    /// </summary>
    public static int FindMatchingClose(string html, string tag, int openPos)
    {
        var depth = 0;
        var pos = openPos;
        var closePattern = $"</{tag}>";

        while (pos < html.Length)
        {
            var nextOpen = FindTagOpen(html, $"<{tag}", pos + 1);
            var nextClose = html.IndexOf(closePattern, pos + 1, StringComparison.OrdinalIgnoreCase);

            if (nextClose == -1)
                return -1;

            if (nextOpen != -1 && nextOpen < nextClose)
            {
                depth++;
                pos = nextOpen;
            }
            else
            {
                if (depth == 0)
                    return nextClose + closePattern.Length;

                depth--;
                pos = nextClose;
            }
        }

        return -1;
    }

    /// <summary>
    /// Check whether an opening tag contains a specific CSS class token.
    /// Token-based: class="foo bar baz" matches "bar".
    /// </summary>
    public static bool HasClass(string openingTag, string className)
    {
        var classValue = GetAttribute(openingTag, "class");
        if (classValue == null) return false;
        return classValue.Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .Any(c => c.Equals(className, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>
    /// Find an opening tag pattern, ensuring it's a real tag boundary
    /// (not a prefix match like &lt;divx matching &lt;div).
    /// </summary>
    private static int FindTagOpen(string html, string pattern, int startPos)
    {
        var pos = startPos;
        while (pos < html.Length)
        {
            var idx = html.IndexOf(pattern, pos, StringComparison.OrdinalIgnoreCase);
            if (idx == -1) return -1;

            var afterIdx = idx + pattern.Length;
            if (afterIdx >= html.Length) return idx;

            var nextChar = html[afterIdx];
            if (nextChar is ' ' or '>' or '/' or '\n' or '\r' or '\t')
                return idx;

            pos = idx + 1;
        }
        return -1;
    }
}
