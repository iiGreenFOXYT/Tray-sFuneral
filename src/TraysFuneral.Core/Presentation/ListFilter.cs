using System.Globalization;

namespace TraysFuneral.Core.Presentation;

/// <summary>
/// The search box rule shared by both pages: every word typed must appear in at least one of the item's fields,
/// ignoring case and accents. An empty query matches everything.
/// </summary>
public static class ListFilter
{
    private const CompareOptions Options = CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace | CompareOptions.IgnoreWidth;

    /// <summary>Returns whether <paramref name="query"/> matches any of <paramref name="fields"/>.</summary>
    public static bool Matches(string? query, params string?[] fields)
    {
        if (string.IsNullOrWhiteSpace(query))
            return true;

        var compare = CultureInfo.InvariantCulture.CompareInfo;
        return query.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)
            .All(word => fields.Any(field => !string.IsNullOrEmpty(field) && compare.IndexOf(field, word, Options) >= 0));
    }
}
