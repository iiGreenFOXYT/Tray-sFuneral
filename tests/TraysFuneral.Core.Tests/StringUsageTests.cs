using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace TraysFuneral.Core.Tests;

/// <summary>
/// Every string the code or the XAML asks for exists in the resource files, so a new key cannot ship as its raw name.
/// </summary>
public class StringUsageTests
{
    private static string RepoRoot([CallerFilePath] string path = "")
        => Path.GetFullPath(Path.Combine(Path.GetDirectoryName(path)!, "..", ".."));

    private static HashSet<string> Keys()
        => XDocument.Load(Path.Combine(RepoRoot(), "src", "TraysFuneral", "Strings", "en-US", "Resources.resw"))
            .Root!.Elements("data").Select(d => (string)d.Attribute("name")!).ToHashSet();

    private static IEnumerable<string> Sources(string pattern)
        => Directory.EnumerateFiles(Path.Combine(RepoRoot(), "src"), pattern, SearchOption.AllDirectories)
            .Where(f => !f.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.Ordinal)
                        && !f.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}", StringComparison.Ordinal));

    [Fact]
    public void Every_key_the_code_names_exists()
    {
        var keys = Keys();
        var used = Sources("*.cs")
            .SelectMany(f => Regex.Matches(File.ReadAllText(f),
                    // Keys passed to Get or Format, and keys handed around by name (status lines, dialogs, notes).
                    @"(?:\.(?:Get|Format)\(\s*""(?<key>[A-Za-z]+)"")|""(?<key>(?:Status|Confirm|Location|Note|Dialog)[A-Z][A-Za-z]+)""")
                .Select(m => m.Groups["key"].Value))
            .ToHashSet();

        Assert.NotEmpty(used);
        Assert.Empty(used.Except(keys));
    }

    [Fact]
    public void Every_xuid_has_at_least_one_string()
    {
        var keys = Keys();
        var uids = Sources("*.xaml")
            .SelectMany(f => Regex.Matches(File.ReadAllText(f), @"x:Uid=""([^""]+)""").Select(m => m.Groups[1].Value))
            .ToHashSet();

        Assert.NotEmpty(uids);
        var missing = uids.Where(uid => !keys.Any(k => k.StartsWith(uid + ".", StringComparison.Ordinal))).ToList();
        Assert.True(missing.Count == 0, "No strings for x:Uid " + string.Join(", ", missing));
    }

    [Fact]
    public void Every_quick_tool_and_counted_string_has_its_keys()
    {
        var keys = Keys();
        var needed = Enum.GetNames<TraysFuneral.Core.Models.QuickToolId>()
            .SelectMany(id => new[] { $"Tool{id}", $"Tool{id}Help", $"Tool{id}Keywords" })
            .Concat(new[] { "One", "Two", "Few", "Many" }.Select(form => "ProcessCount" + form));

        Assert.Empty(needed.Except(keys));
    }
}
