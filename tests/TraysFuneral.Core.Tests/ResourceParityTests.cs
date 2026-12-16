using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace TraysFuneral.Core.Tests;

/// <summary>
/// Every string exists in English and Arabic, with the same placeholders, and Arabic lays out right to left.
/// </summary>
public class ResourceParityTests
{
    private static readonly string[] Languages = ["en-US", "ar"];

    private static string RepoRoot([CallerFilePath] string path = "")
        => Path.GetFullPath(Path.Combine(Path.GetDirectoryName(path)!, "..", ".."));

    private static Dictionary<string, string> Load(string language)
        => XDocument.Load(Path.Combine(RepoRoot(), "src", "TraysFuneral", "Strings", language, "Resources.resw"))
            .Root!.Elements("data")
            .ToDictionary(d => (string)d.Attribute("name")!, d => (string?)d.Element("value") ?? "");

    [Fact]
    public void Every_language_has_the_same_keys()
    {
        var english = Load("en-US");
        foreach (var language in Languages.Skip(1))
            Assert.Equal(english.Keys.Order(), Load(language).Keys.Order());
    }

    [Fact]
    public void No_value_is_empty()
    {
        foreach (var language in Languages)
            Assert.All(Load(language), kv => Assert.False(string.IsNullOrWhiteSpace(kv.Value), $"{language}: {kv.Key}"));
    }

    [Fact]
    public void Placeholders_match()
    {
        var english = Load("en-US");
        var arabic = Load("ar");
        foreach (var (key, value) in english)
            Assert.Equal(Placeholders(value), Placeholders(arabic[key]));

        static string[] Placeholders(string s) => Regex.Matches(s, @"\{\d+\}").Select(m => m.Value).Order().ToArray();
    }

    [Fact]
    public void Flow_direction_matches_the_language()
    {
        Assert.Equal("LeftToRight", Load("en-US")["FlowDirection"]);
        Assert.Equal("RightToLeft", Load("ar")["FlowDirection"]);
    }

    [Fact]
    public void No_dashes_used_as_punctuation()
    {
        foreach (var language in Languages)
            Assert.All(Load(language), kv => Assert.DoesNotMatch("[\u2013\u2014]", kv.Value));
    }
}
