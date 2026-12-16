using System.Globalization;
using TraysFuneral.Core.Presentation;
using TraysFuneral.Core.Tests.Fakes;

namespace TraysFuneral.Core.Tests;

public class ListFilterTests
{
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void An_empty_query_matches_everything(string? query)
        => Assert.True(ListFilter.Matches(query, "Discord"));

    [Fact]
    public void Matching_ignores_case()
        => Assert.True(ListFilter.Matches("disc", "Discord"));

    [Fact]
    public void Every_word_must_match_some_field()
    {
        Assert.True(ListFilter.Matches("steam program", "Steam", @"C:\Program Files\Steam\steam.exe"));
        Assert.False(ListFilter.Matches("steam discord", "Steam", @"C:\Program Files\Steam\steam.exe"));
    }

    [Fact]
    public void Arabic_diacritics_do_not_stop_a_match()
        => Assert.True(ListFilter.Matches("معطل", "مُعطّل"));

    [Fact]
    public void Missing_fields_are_skipped()
        => Assert.False(ListFilter.Matches("x", null, ""));
}

public class MemoryFormatTests
{
    private readonly FakeLocalizer _text = new();

    public MemoryFormatTests() => CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;

    [Fact]
    public void Unknown_memory_is_blank()
    {
        Assert.Equal("", MemoryFormat.Format(null, _text));
        Assert.Equal("", MemoryFormat.Format(-1, _text));
    }

    [Theory]
    [InlineData(0L, "MemoryMegabytes[1]")]
    [InlineData(150L * 1024 * 1024, "MemoryMegabytes[150]")]
    [InlineData(1000L * 1024 * 1024, "MemoryMegabytes[1,000]")]
    [InlineData(1536L * 1024 * 1024, "MemoryGigabytes[1.5]")]
    public void Megabytes_below_a_gigabyte_then_gigabytes(long bytes, string expected)
        => Assert.Equal(expected, MemoryFormat.Format(bytes, _text));
}

public class WindowsPathTests
{
    [Theory]
    [InlineData(@"C:\Program Files\App\app.exe", true)]
    [InlineData("c:/tools/app.exe", true)]
    [InlineData(@"\\server\share\app.exe", true)]
    [InlineData("app.exe", false)]
    [InlineData(@"C:app.exe", false)]
    [InlineData("%windir%\\app.exe", false)]
    [InlineData("", false)]
    [InlineData(null, false)]
    public void Only_drive_and_unc_paths_are_full(string? path, bool expected)
        => Assert.Equal(expected, WindowsPath.IsFullPath(path));
}
