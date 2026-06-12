using InfoTrack.Core.Services;

namespace InfoTrack.Tests.Services;

public class PhoneNormaliserTests
{
    [Theory]
    [InlineData("tel: 0161 833 1212", "0161 833 1212")]
    [InlineData("tel:01616677782", "01616677782")]
    [InlineData("TEL: 0117 9264 121", "0117 9264 121")]
    public void Normalise_StripsTelPrefix(string raw, string expected)
    {
        Assert.Equal(expected, PhoneNormaliser.Normalise(raw));
    }

    [Theory]
    [InlineData("  0161   833    1212  ", "0161 833 1212")]
    [InlineData("+44 (0)345 634 2600", "+44 (0)345 634 2600")]
    [InlineData("0161 834 4722", "0161 834 4722")]
    public void Normalise_TidiesWhitespaceWithoutReformatting(string raw, string expected)
    {
        Assert.Equal(expected, PhoneNormaliser.Normalise(raw));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("tel:")]
    public void Normalise_NullOrEmpty_ReturnsNull(string? raw)
    {
        Assert.Null(PhoneNormaliser.Normalise(raw));
    }
}
