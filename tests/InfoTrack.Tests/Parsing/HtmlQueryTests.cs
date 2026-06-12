using InfoTrack.Infrastructure.Parsing;

namespace InfoTrack.Tests.Parsing;

public class HtmlQueryTests
{
    [Fact]
    public void FindAll_ByTag_FindsElements()
    {
        var html = "<div><p>First</p><p>Second</p></div>";
        var results = HtmlQuery.FindAll(html, "p");

        Assert.Equal(2, results.Count);
        Assert.Equal("First", results[0].Text);
        Assert.Equal("Second", results[1].Text);
    }

    [Fact]
    public void FindAll_ByTagAndClass_FiltersCorrectly()
    {
        var html = """<div class="a">Yes</div><div class="b">No</div><div class="a extra">Also</div>""";
        var results = HtmlQuery.FindAll(html, "div", "a");

        Assert.Equal(2, results.Count);
        Assert.Equal("Yes", results[0].Text);
        Assert.Equal("Also", results[1].Text);
    }

    [Fact]
    public void FindAll_ClassMatchIsTokenBased_NotSubstring()
    {
        var html = """<div class="item-small">Match</div><div class="item-smaller">NoMatch</div>""";
        var results = HtmlQuery.FindAll(html, "div", "item-small");

        Assert.Single(results);
        Assert.Equal("Match", results[0].Text);
    }

    [Fact]
    public void FindAll_NestedElements_DepthCounted()
    {
        var html = "<div class=\"outer\"><div class=\"inner\">Deep</div></div><div class=\"outer\">Sibling</div>";
        var results = HtmlQuery.FindAll(html, "div", "outer");

        Assert.Equal(2, results.Count);
        Assert.Contains("Deep", results[0].Text);
        Assert.Equal("Sibling", results[1].Text);
    }

    [Fact]
    public void FindFirst_ReturnsFirstMatch()
    {
        var html = "<span>A</span><span>B</span>";
        var result = HtmlQuery.FindFirst(html, "span");

        Assert.NotNull(result);
        Assert.Equal("A", result.Text);
    }

    [Fact]
    public void FindFirst_NoMatch_ReturnsNull()
    {
        var result = HtmlQuery.FindFirst("<div>Hello</div>", "span");
        Assert.Null(result);
    }

    [Fact]
    public void GetAttribute_DoubleQuoted()
    {
        var html = """<a href="/foo.html" class="link">Text</a>""";
        Assert.Equal("/foo.html", HtmlQuery.GetAttribute(html, "href"));
        Assert.Equal("link", HtmlQuery.GetAttribute(html, "class"));
    }

    [Fact]
    public void GetAttribute_SingleQuoted()
    {
        var html = "<a href='/bar.html'>Text</a>";
        Assert.Equal("/bar.html", HtmlQuery.GetAttribute(html, "href"));
    }

    [Fact]
    public void GetAttribute_Missing_ReturnsNull()
    {
        var html = "<a href=\"/foo.html\">Text</a>";
        Assert.Null(HtmlQuery.GetAttribute(html, "class"));
    }

    [Fact]
    public void GetAttribute_DecodesEntities()
    {
        var html = """<a title="Smith &amp; Jones">Text</a>""";
        Assert.Equal("Smith & Jones", HtmlQuery.GetAttribute(html, "title"));
    }

    [Fact]
    public void GetText_StripsTagsAndDecodes()
    {
        var html = "<b>Hello</b> &amp; <i>World</i>";
        Assert.Equal("Hello & World", HtmlQuery.GetText(html));
    }

    [Fact]
    public void GetText_NormalisesWhitespace()
    {
        var html = "  Lots   of   \n  spaces  ";
        Assert.Equal("Lots of spaces", HtmlQuery.GetText(html));
    }

    [Fact]
    public void GetText_HandlesNbsp()
    {
        var html = "Before&nbsp;After";
        Assert.Equal("Before After", HtmlQuery.GetText(html));
    }

    [Fact]
    public void GetDirectText_StopsAtFirstChild()
    {
        var html = "Firm Name<span class=\"badge\">Verified</span>";
        Assert.Equal("Firm Name", HtmlQuery.GetDirectText(html));
    }

    [Fact]
    public void GetDirectText_NoChildren_ReturnsAll()
    {
        Assert.Equal("Just text", HtmlQuery.GetDirectText("Just text"));
    }

    [Fact]
    public void Count_FindsOccurrences()
    {
        var html = """<div class="star-full"></div><div class="star-full"></div><div class="star-half"></div>""";
        Assert.Equal(2, HtmlQuery.Count(html, "star-full"));
        Assert.Equal(1, HtmlQuery.Count(html, "star-half"));
        Assert.Equal(0, HtmlQuery.Count(html, "star-none"));
    }

    [Fact]
    public void HasClass_ExactTokenMatch()
    {
        var tag = """<div class="result-item item-small featured">""";
        Assert.True(HtmlQuery.HasClass(tag, "result-item"));
        Assert.True(HtmlQuery.HasClass(tag, "item-small"));
        Assert.True(HtmlQuery.HasClass(tag, "featured"));
        Assert.False(HtmlQuery.HasClass(tag, "result"));
        Assert.False(HtmlQuery.HasClass(tag, "item"));
    }

    [Fact]
    public void HtmlSlice_ChainsQueries()
    {
        var html = """
            <div class="card">
                <h2><span class="name">Acme Corp</span></h2>
                <a class="link" href="/acme.html">View</a>
                <div class="details">
                    <span class="phone">0123 456 789</span>
                </div>
            </div>
            """;

        var card = HtmlQuery.FindFirst(html, "div", "card");
        Assert.NotNull(card);

        Assert.Equal("Acme Corp", card.QueryFirst("span", "name")?.Text);
        Assert.Equal("/acme.html", card.QueryFirst("a", "link")?.Attr("href"));
        Assert.Equal("0123 456 789", card.QueryFirst("div", "details")?.QueryFirst("span", "phone")?.Text);
    }

    [Fact]
    public void HtmlSlice_QueryAll_FindsMultiple()
    {
        var html = "<ul><li>A</li><li>B</li><li>C</li></ul>";
        var ul = HtmlQuery.FindFirst(html, "ul");

        Assert.NotNull(ul);
        var items = ul.QueryAll("li");
        Assert.Equal(3, items.Count);
        Assert.Equal("A", items[0].Text);
        Assert.Equal("C", items[2].Text);
    }

    [Fact]
    public void FindMatchingClose_DeeplyNested()
    {
        var html = "<div><div><div>Deep</div></div></div>After";
        var end = HtmlQuery.FindMatchingClose(html, "div", 0);

        Assert.Equal(html.IndexOf("After", StringComparison.Ordinal), end);
    }

    [Fact]
    public void FindAll_DoesNotMatchPartialTagNames()
    {
        var html = "<div>Yes</div><divx>No</divx><dividend>No</dividend>";
        var results = HtmlQuery.FindAll(html, "div");

        Assert.Single(results);
        Assert.Equal("Yes", results[0].Text);
    }

    [Fact]
    public void FindAll_VoidElements_Handled()
    {
        var html = """<input type="text" class="field"/><input type="hidden" class="field">""";
        var results = HtmlQuery.FindAll(html, "input", "field");

        Assert.Equal(2, results.Count);
    }
}
