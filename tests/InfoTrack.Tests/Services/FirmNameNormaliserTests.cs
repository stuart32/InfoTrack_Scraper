using InfoTrack.Core.Services;

namespace InfoTrack.Tests.Services;

public class FirmNameNormaliserTests
{
    [Theory]
    [InlineData("Hanne & Co Solicitors LLP", "hanne and co")]
    [InlineData("hanne and co", "hanne and co")]
    [InlineData("Owen & Co Solicitors", "owen and co")]
    [InlineData("Owen-Co", "owen co")]
    [InlineData("AMPHLETT LISSIMORE", "amphlett lissimore")]
    [InlineData("Amphlett Lissimore Solicitors", "amphlett lissimore")]
    [InlineData("CLH", "clh")]
    [InlineData("Clh", "clh")]
    public void Normalise_ProducesCrossSourceKey(string input, string expected)
    {
        Assert.Equal(expected, FirmNameNormaliser.Normalise(input));
    }

    [Theory]
    [InlineData("Ashtons Solicitors Limited", "Ashtons Solicitors Ltd")]
    [InlineData("Glovers Solicitors LLP", "Glovers Solicitors")]
    [InlineData("Hanne & Co", "Hanne and Co")]
    public void Normalise_VariantsMatch(string name1, string name2)
    {
        Assert.Equal(
            FirmNameNormaliser.Normalise(name1),
            FirmNameNormaliser.Normalise(name2));
    }

    [Theory]
    [InlineData("")]
    [InlineData(null)]
    [InlineData("   ")]
    public void Normalise_EmptyInput_ReturnsEmpty(string? input)
    {
        Assert.Equal("", FirmNameNormaliser.Normalise(input!));
    }

    [Fact]
    public void Normalise_DifferentFirms_DontCollide()
    {
        // These should NOT match
        Assert.NotEqual(
            FirmNameNormaliser.Normalise("Smith Jones"),
            FirmNameNormaliser.Normalise("Jones Smith"));
    }
}
