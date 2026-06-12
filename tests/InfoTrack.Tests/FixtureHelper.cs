namespace InfoTrack.Tests;

public static class FixtureHelper
{
    public static string LoadFixture(string city)
    {
        var path = Path.Combine("fixtures", $"{city}.html");
        return File.ReadAllText(path);
    }

    public static string LoadTsdFixture(string city)
    {
        var path = Path.Combine("fixtures", $"tsd-{city}.html");
        return File.ReadAllText(path);
    }
}
