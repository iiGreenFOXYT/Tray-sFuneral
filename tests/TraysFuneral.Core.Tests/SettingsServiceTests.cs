using TraysFuneral.Core.Models;
using TraysFuneral.Core.Presentation;
using TraysFuneral.Core.Services;
using TraysFuneral.Core.Tests.Fakes;

namespace TraysFuneral.Core.Tests;

public class SettingsServiceTests
{
    [Fact]
    public void A_missing_file_gives_the_defaults_and_writes_nothing()
    {
        var file = new FakeSettingsFile();

        var settings = new SettingsService(file).Current;

        Assert.Equal("Win+Alt+A", settings.Hotkey);
        Assert.False(settings.ShowAllIcons);
        Assert.Empty(settings.Pinned);
        Assert.Equal(0, file.Writes);
    }

    [Fact]
    public void Changes_are_saved_and_read_back()
    {
        var file = new FakeSettingsFile();
        new SettingsService(file).Update(s =>
        {
            s.Pinned.Add(new PinnedApp(@"C:\Steam\steam.exe", "Steam"));
            s.PriorPromotions["1"] = null;
        });

        var read = new SettingsService(file).Current;

        Assert.Equal(new PinnedApp(@"C:\Steam\steam.exe", "Steam"), Assert.Single(read.Pinned));
        Assert.True(read.PriorPromotions.ContainsKey("1"));
        Assert.Null(read.PriorPromotions["1"]);
    }

    [Theory]
    [InlineData("{ not json")]
    [InlineData("{\"Pinned\": null, \"PriorPromotions\": null, \"Hotkey\": null}")]
    public void A_broken_file_gives_usable_settings(string text)
    {
        var settings = new SettingsService(new FakeSettingsFile { Text = text }).Current;

        Assert.NotNull(settings.Pinned);
        Assert.NotNull(settings.PriorPromotions);
        Assert.NotNull(settings.Hotkey);
    }

    [Fact]
    public void An_unreadable_file_gives_the_defaults()
        => Assert.Equal("Win+Alt+A", new SettingsService(new FakeSettingsFile { ReadThrows = true }).Current.Hotkey);

    [Theory]
    [InlineData(1, "CountOne")]
    [InlineData(2, "CountTwo")]
    [InlineData(3, "CountFew")]
    [InlineData(10, "CountFew")]
    [InlineData(11, "CountMany")]
    [InlineData(100, "CountMany")]
    [InlineData(103, "CountFew")]
    [InlineData(0, "CountMany")]
    public void Plural_keys_follow_the_Arabic_forms(long count, string expected)
        => Assert.Equal(expected, Plural.Key("Count", count));

    [Theory]
    [InlineData(@"C:\Program Files\Steam\steam.exe", "steam")]
    [InlineData(@"""C:\A\b.c.exe""", "b.c")]
    [InlineData("noext", "noext")]
    public void File_names_come_from_Windows_paths_on_any_OS(string path, string expected)
        => Assert.Equal(expected, WindowsPath.FileNameWithoutExtension(path));

    [Fact]
    public void Same_file_ignores_case_quotes_and_slashes()
    {
        Assert.True(WindowsPath.SameFile(@"C:\A\B.exe", @"""c:/a/b.EXE"""));
        Assert.False(WindowsPath.SameFile(@"C:\A\B.exe", null));
    }
}
