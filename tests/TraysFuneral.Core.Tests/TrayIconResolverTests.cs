using TraysFuneral.Core.Models;
using TraysFuneral.Core.Services;
using TraysFuneral.Core.Tests.Fakes;

namespace TraysFuneral.Core.Tests;

public class TrayIconResolverTests
{
    private static readonly ScreenRect TaskbarSpot = new(1800, 1040, 1824, 1064);
    private readonly FakeProcessHost _host = new();
    private readonly FakeTrayShell _shell = new();

    private List<TrayIcon> Resolve(params NotifyIconRecord[] records)
        => TrayIconResolver.FromRecords(records, _host.ListProcesses(), _shell.ListWindows(), _shell);

    [Fact]
    public void A_record_is_live_when_a_window_of_its_program_owns_the_icon()
    {
        var discord = _host.Add(2000, "Discord");
        var reference = _shell.AddIcon(0x100, 2000, uid: 7, TaskbarSpot);
        var record = new NotifyIconRecord("1", discord.ExePath, "Discord", 7, null, 1);

        var icon = Assert.Single(Resolve(record));

        Assert.Equal(2000, icon.Pid);
        Assert.Equal(reference, icon.Ref);
        Assert.Equal("Discord", icon.Tooltip);
        Assert.Equal(TaskbarSpot, icon.Bounds);
        Assert.False(icon.IsHidden);
    }

    [Fact]
    public void A_stale_record_is_left_out()
    {
        var steam = _host.Add(2000, "steam");
        _shell.Windows.Add(new ShellWindow(0x100, 2000)); // A window that owns no icon.

        Assert.Empty(Resolve(new NotifyIconRecord("1", steam.ExePath, "Steam", 1, null, 0)));
    }

    [Fact]
    public void A_record_whose_program_is_not_running_is_left_out_without_asking_Windows()
    {
        Assert.Empty(Resolve(new NotifyIconRecord("1", @"C:\Program Files\Zoom\Zoom.exe", "Zoom", 1, null, 1)));
        Assert.Empty(_shell.Asked);
    }

    [Fact]
    public void The_owner_is_the_process_whose_window_has_the_icon_not_the_oldest()
    {
        var path = @"C:\Program Files\Discord\Discord.exe";
        _host.Processes[2000] = new ProcessSnapshot(2000, "Discord", 1, path, FakeProcessHost.Started);
        _host.Processes[2001] = new ProcessSnapshot(2001, "Discord", 1, path, FakeProcessHost.Started.AddMinutes(1));
        _shell.Windows.Add(new ShellWindow(0x100, 2000));
        _shell.AddIcon(0x200, 2001, uid: 1, TaskbarSpot);

        var icon = Assert.Single(Resolve(new NotifyIconRecord("1", path, "Discord", 1, null, 1)));

        Assert.Equal(2001, icon.Pid);
    }

    [Fact]
    public void An_icon_registered_by_guid_is_found_without_its_window()
    {
        var app = _host.Add(2000, "Teams");
        var guid = Guid.NewGuid();
        _shell.Icons[new TrayIconRef(0, 0, guid)] = TaskbarSpot;

        var icon = Assert.Single(Resolve(new NotifyIconRecord("1", app.ExePath, "Teams", 0, guid, null)));

        Assert.Equal(2000, icon.Pid);
        Assert.True(icon.IsHidden); // Not promoted yet.
    }

    [Fact]
    public void Paths_compare_without_case_quotes_or_long_path_prefix()
    {
        _host.Processes[2000] = new ProcessSnapshot(2000, "steam", 1, @"\\?\C:\PROGRAM FILES\Steam\steam.exe", FakeProcessHost.Started);
        _shell.AddIcon(0x100, 2000, 1, TaskbarSpot);

        Assert.Single(Resolve(new NotifyIconRecord("1", @"""c:/program files/steam/steam.exe""", "Steam", 1, null, 1)));
    }

    [Fact]
    public void Merge_takes_the_live_name_from_the_icon_at_the_same_place_and_keeps_taskbar_order()
    {
        var fromRecords = new List<TrayIcon>
        {
            new(2000, "Discord", new TrayIconRef(1, 1), false, null, new ScreenRect(100, 0, 124, 24)),
            new(2001, "Steam", new TrayIconRef(2, 1), true, null, new ScreenRect(0, 0, 0, 0)),
        };
        var shown = new List<TrayIcon>
        {
            new(0, "OneDrive - Up to date", Bounds: new ScreenRect(50, 0, 74, 24)),
            new(0, "Discord - 3 unread", Bounds: new ScreenRect(100, 0, 124, 24)),
        };

        var merged = TrayIconResolver.Merge(shown, fromRecords);

        Assert.Equal(new[] { "OneDrive - Up to date", "Discord - 3 unread", "Steam" }, merged.Select(i => i.Tooltip));
        Assert.Equal(new[] { 0, 2000, 2001 }, merged.Select(i => i.Pid));
        Assert.True(merged[2].IsHidden);
    }

    [Theory]
    [InlineData("Discord", "Discord", true)]
    [InlineData("discord - 3 unread", "Discord", true)]
    [InlineData("Steam: Online", "Steam", true)]
    [InlineData("Steamworks", "Steam", false)]
    [InlineData("Go", "Go", false)]
    [InlineData("Zoom", null, false)]
    public void Names_match_alone_or_followed_by_status(string iconName, string? programName, bool expected)
        => Assert.Equal(expected, TrayIconResolver.NameMatches(iconName, programName));

    [Fact]
    public void An_icon_without_a_program_is_matched_by_description_when_one_program_matches()
    {
        var obs = _host.Add(2000, "obs64");
        _host.Add(2001, "notepad");
        _host.Descriptions[obs.ExePath!] = "OBS Studio";

        var owner = TrayIconResolver.FindOwnerByName(new TrayIcon(0, "OBS Studio - Recording"), _host.ListProcesses(), _host.GetFileDescription);

        Assert.Equal(2000, owner?.Pid);
    }

    [Fact]
    public void An_icon_whose_name_fits_two_programs_stays_unidentified()
    {
        _host.Add(2000, "Helper", path: @"C:\A\Helper.exe");
        _host.Add(2001, "Helper", path: @"C:\B\Helper.exe");

        Assert.Null(TrayIconResolver.FindOwnerByName(new TrayIcon(0, "Helper"), _host.ListProcesses(), _ => null));
    }

    [Fact]
    public void An_icon_with_a_recorded_path_is_matched_by_path()
    {
        var path = @"C:\Program Files\Zoom\Zoom.exe";
        _host.Processes[2000] = new ProcessSnapshot(2000, "Zoom", 1, path, FakeProcessHost.Started.AddMinutes(5));
        _host.Processes[2001] = new ProcessSnapshot(2001, "Zoom", 1, path, FakeProcessHost.Started);

        var owner = TrayIconResolver.FindOwnerByName(new TrayIcon(0, "Something else", ExecutablePath: path), _host.ListProcesses(), _ => null);

        Assert.Equal(2001, owner?.Pid);
    }
}
