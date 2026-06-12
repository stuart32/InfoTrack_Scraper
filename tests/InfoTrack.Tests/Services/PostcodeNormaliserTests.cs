using InfoTrack.Core.Services;

namespace InfoTrack.Tests.Services;

public class PostcodeNormaliserTests
{
    [Theory]
    [InlineData("80-86 Westow Street, London, SE19 3AF", "SE19 3AF")]
    [InlineData("18 The Power Station, Battersea, London SW11 8BZ", "SW11 8BZ")]
    [InlineData("40 Bank Street, , London E14 5AB", "E14 5AB")]
    [InlineData("1 Manor Row, Bradford, West Yorkshire BD1 4PB", "BD1 4PB")]
    public void Extract_ValidPostcode_ReturnsNormalised(string address, string expected)
    {
        Assert.Equal(expected, PostcodeNormaliser.Extract(address));
    }

    [Theory]
    [InlineData("631 Seven Sisters Road, Seven Sisters, London N15 5LE", "N15 5LE")]
    [InlineData("139 Upper Richmond Road, London, &nbsp;SW15 2TN", "SW15 2TN")]
    public void Extract_WithNbsp_StripsAndReturnsPostcode(string address, string expected)
    {
        Assert.Equal(expected, PostcodeNormaliser.Extract(address));
    }

    [Fact]
    public void Extract_NoPostcode_ReturnsNull()
    {
        var address = "Qualitysolicitors, Expert Legal Advice For Individuals And Businesses, In Over 100 Locations,";
        Assert.Null(PostcodeNormaliser.Extract(address));
    }

    [Fact]
    public void Extract_IncompletePostcode_ReturnsNull()
    {
        var address = "1st Floor Malik House, 29 Manor Row, Bradford, West Yorkshire BD1 4P";
        Assert.Null(PostcodeNormaliser.Extract(address));
    }

    [Fact]
    public void Extract_MalformedOInsteadOfZero_ReturnsNull()
    {
        // Source has "M21 OBQ" (letter O instead of zero) — inward code must be digit+2 letters
        var address = "446 Barlow Moor Road, Chorlton, Manchester, M21 OBQ";
        Assert.Null(PostcodeNormaliser.Extract(address));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Extract_NullOrEmpty_ReturnsNull(string? address)
    {
        Assert.Null(PostcodeNormaliser.Extract(address));
    }

    [Fact]
    public void Extract_LowercasePostcode_ReturnsUppercase()
    {
        var address = "Some Street, London sw1a 1aa";
        Assert.Equal("SW1A 1AA", PostcodeNormaliser.Extract(address));
    }
}
