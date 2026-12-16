using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;

namespace TraysFuneral.Core.Tests;

/// <summary>
/// Every icon the XAML names exists in the generated Saqr Icons file, and the file keeps its attribution.
/// The file is made by scripts/sync-icons.mjs; see docs/ICON-LICENSES.md.
/// </summary>
public class SaqrIconsTests
{
    private static string AppFolder([CallerFilePath] string path = "")
        => Path.GetFullPath(Path.Combine(Path.GetDirectoryName(path)!, "..", "..", "src", "TraysFuneral"));

    private static string Generated => File.ReadAllText(Path.Combine(AppFolder(), "Icons", "SaqrIcons.g.cs"));

    private static HashSet<string> GeneratedNames()
        => Regex.Matches(Generated, @"\[""([a-z0-9-]+)""\] = ""M").Select(m => m.Groups[1].Value).ToHashSet();

    private static HashSet<string> UsedNames()
        => Directory.EnumerateFiles(AppFolder(), "*.xaml", SearchOption.AllDirectories)
            .SelectMany(f => Regex.Matches(File.ReadAllText(f), @"<icons:SaqrIcon\b[^>]*\bIcon=""([^""]+)""").Select(m => m.Groups[1].Value))
            .ToHashSet();

    [Fact]
    public void Every_icon_used_in_xaml_is_generated()
    {
        var used = UsedNames();
        Assert.NotEmpty(used);
        Assert.Empty(used.Except(GeneratedNames()));
    }

    [Fact]
    public void Every_generated_icon_is_used()
        => Assert.Empty(GeneratedNames().Except(UsedNames()));

    [Fact]
    public void Generated_file_keeps_the_attribution()
    {
        Assert.Contains("Icons provided by Saqr Icons (https://icons.saqrcorp.tech/), based on Lucide (https://lucide.dev/).", Generated);
        Assert.Contains("Licensed under CC BY 4.0 and ISC.", Generated);
    }
}
