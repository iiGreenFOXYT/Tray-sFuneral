namespace TraysFuneral.Core.Presentation;

/// <summary>
/// Picks the resource key for a count. Arabic has separate forms for one, two, three to ten, and eleven and up, so
/// every counted string has four keys: <c>Key.One</c>, <c>Key.Two</c>, <c>Key.Few</c> and <c>Key.Many</c>. English
/// writes the last three the same way.
/// </summary>
public static class Plural
{
    /// <summary>Returns <paramref name="key"/> with the suffix for <paramref name="count"/>.</summary>
    public static string Key(string key, long count)
    {
        var lastTwo = Math.Abs(count) % 100;
        var suffix = count switch
        {
            1 => "One",
            2 => "Two",
            _ when lastTwo is >= 3 and <= 10 => "Few",
            _ => "Many",
        };
        return key + suffix;
    }
}
