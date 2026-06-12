namespace InfoTrack.Infrastructure.Parsing;

/// <summary>
/// A slice of HTML with chainable query methods.
/// Wraps an outer element and its inner content for further drilling.
/// </summary>
public class HtmlSlice
{
    /// <summary>The complete element including opening and closing tags.</summary>
    public string OuterHtml { get; }

    /// <summary>The content between the opening and closing tags.</summary>
    public string InnerHtml { get; }

    /// <summary>Character position in the source HTML where this element starts.</summary>
    public int Start { get; }

    /// <summary>Character position in the source HTML where this element ends.</summary>
    public int End { get; }

    public HtmlSlice(string outerHtml, string innerHtml, int start, int end)
    {
        OuterHtml = outerHtml;
        InnerHtml = innerHtml;
        Start = start;
        End = end;
    }

    /// <summary>All text content, tags stripped and entities decoded.</summary>
    public string Text => HtmlQuery.GetText(InnerHtml);

    /// <summary>Direct text content before the first child element.</summary>
    public string DirectText => HtmlQuery.GetDirectText(InnerHtml);

    /// <summary>Get an attribute value from this element's opening tag.</summary>
    public string? Attr(string name) => HtmlQuery.GetAttribute(OuterHtml, name);

    /// <summary>Check whether this element has a CSS class.</summary>
    public bool HasClass(string className) => HtmlQuery.HasClass(OuterHtml, className);

    /// <summary>Find the first matching child element.</summary>
    public HtmlSlice? QueryFirst(string tag, string? className = null)
        => HtmlQuery.FindFirst(InnerHtml, tag, className);

    /// <summary>Find all matching child elements.</summary>
    public List<HtmlSlice> QueryAll(string tag, string? className = null)
        => HtmlQuery.FindAll(InnerHtml, tag, className);

    /// <summary>Count occurrences of a substring within the inner HTML.</summary>
    public int Count(string pattern) => HtmlQuery.Count(InnerHtml, pattern);

    /// <summary>Check if the inner HTML contains a substring.</summary>
    public bool Contains(string text) => InnerHtml.Contains(text, StringComparison.Ordinal);

    /// <summary>
    /// Extract a regex match from the inner HTML.
    /// Convenience for one-off patterns that don't warrant a dedicated method.
    /// </summary>
    public string? Match(System.Text.RegularExpressions.Regex pattern, int group = 1)
    {
        var match = pattern.Match(InnerHtml);
        return match.Success && match.Groups.Count > group ? match.Groups[group].Value : null;
    }
}
