using InfoTrack.Core.Models;
using InfoTrack.Core.Services;

namespace InfoTrack.Tests.Services;

public class ContentHasherTests
{
    [Fact]
    public void Compute_SameListing_SameHash()
    {
        var listing = MakeListing("test-firm", "Test Firm", "AB1 2CD", "london");
        var hash1 = ContentHasher.Compute(listing);
        var hash2 = ContentHasher.Compute(listing);
        Assert.Equal(hash1, hash2);
    }

    [Fact]
    public void Compute_DifferentName_DifferentHash()
    {
        var listing1 = MakeListing("test-firm", "Test Firm", "AB1 2CD", "london");
        var listing2 = MakeListing("test-firm", "Test Firm Ltd", "AB1 2CD", "london");
        Assert.NotEqual(ContentHasher.Compute(listing1), ContentHasher.Compute(listing2));
    }

    [Fact]
    public void Compute_DifferentPhone_DifferentHash()
    {
        var listing1 = MakeListing("test-firm", "Test Firm", "AB1 2CD", "london", phone: "020 1111 1111");
        var listing2 = MakeListing("test-firm", "Test Firm", "AB1 2CD", "london", phone: "020 2222 2222");
        Assert.NotEqual(ContentHasher.Compute(listing1), ContentHasher.Compute(listing2));
    }

    [Fact]
    public void Compute_DifferentRating_DifferentHash()
    {
        var listing1 = MakeListing("test-firm", "Test Firm", "AB1 2CD", "london", rating: 4.5);
        var listing2 = MakeListing("test-firm", "Test Firm", "AB1 2CD", "london", rating: 3.0);
        Assert.NotEqual(ContentHasher.Compute(listing1), ContentHasher.Compute(listing2));
    }

    [Fact]
    public void Compute_Returns16CharHex()
    {
        var listing = MakeListing("test-firm", "Test Firm", "AB1 2CD", "london");
        var hash = ContentHasher.Compute(listing);
        Assert.Equal(16, hash.Length);
        Assert.Matches("^[0-9A-F]{16}$", hash);
    }

    [Fact]
    public void WithHash_SetsContentHashProperty()
    {
        var listing = MakeListing("test-firm", "Test Firm", "AB1 2CD", "london");
        Assert.Null(listing.ContentHash);

        var hashed = ContentHasher.WithHash(listing);
        Assert.NotNull(hashed.ContentHash);
        Assert.Equal(ContentHasher.Compute(listing), hashed.ContentHash);
    }

    [Fact]
    public void Compute_NullFieldsHandledGracefully()
    {
        var listing = new ParsedListing
        {
            Name = "Test",
            ProfileSlug = "test",
            Address = "123 Street",
            Postcode = null,
            Phone = null,
            Website = null,
            Rating = null,
            ReviewCount = null,
            Description = null,
            Location = "london",
            Source = "solicitors.com"
        };

        var hash = ContentHasher.Compute(listing);
        Assert.NotNull(hash);
        Assert.Equal(16, hash.Length);
    }

    private static ParsedListing MakeListing(
        string slug, string name, string postcode, string location,
        string? phone = "020 1234 5678", double? rating = null)
    {
        return new ParsedListing
        {
            Name = name,
            ProfileSlug = slug,
            Address = $"123 Test Street, {location}, {postcode}",
            Postcode = postcode,
            Phone = phone,
            Website = null,
            Rating = rating,
            ReviewCount = rating is not null ? 10 : null,
            Location = location,
            Source = "solicitors.com"
        };
    }
}
