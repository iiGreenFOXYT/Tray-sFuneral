using TraysFuneral.Core.Models;
using TraysFuneral.Core.Services;
using TraysFuneral.Core.Tests.Fakes;

namespace TraysFuneral.Core.Tests;

/// <summary>The tray scan as it runs on Windows 11: records, windows and UI Automation names together.</summary>
public class TrayAppServiceRecordTests
{
    private const long Megabyte = 1024 * 1024;
    private static readonly ScreenRect Spot = new(1800, 1040, 1824, 1064);
    private readonly FakeTrayIconSource _icons = new();
    private readonly FakeProcessHost _host = new();
    private readonly FakeTrayShell _shell = new();
    private readonly FakeNotifyIconStore _records = new();
    private readonly FakeTrayIconInvoker _invoker = new();
    private readonly TrayAppService _service;

    public TrayAppServiceRecordTests()
        => _service = new TrayAppService(_icons, _host, TestSystem.Guard, _shell, _records, _invoker);

    [Fact]
    public async Task An_app_found_through_its_record_adds_up_every_process_of_its_program()
    {
        var path = @"C:\Users\K\AppData\Local\Discord\Discord.exe";
        _host.Processes[2000] = new ProcessSnapshot(2000, "Discord", 1, path, FakeProcessHost.Started, 300 * Megabyte);
        _host.Processes[2001] = new ProcessSnapshot(2001, "Discord", 1, path, FakeProcessHost.Started.AddSeconds(1), 200 * Megabyte);
        _records.Add("1", path, "Discord");
        var reference = _shell.AddIcon(0x100, 2000, 1, Spot);
        _icons.Icons.Add(new TrayIcon(0, "Discord - 3 unread", Bounds: Spot));

        var app = Assert.Single(await _service.ScanAsync());

        Assert.Equal(2000, app.Pid);
        Assert.Equal("Discord - 3 unread", app.Name);
        Assert.Equal(reference, app.IconRef);
        Assert.Equal(500 * Megabyte, app.MemoryBytes);
        Assert.Equal(2, app.ProcessCount);
        Assert.True(app.CanControl);
    }

    [Fact]
    public async Task A_hidden_icon_is_listed_from_its_record_with_the_recorded_tooltip()
    {
        var steam = _host.Add(2000, "steam");
        _records.Add("1", steam.ExePath!, "Steam", promoted: 0);
        _shell.AddIcon(0x100, 2000, 1, new ScreenRect(0, 0, 0, 0));

        var app = Assert.Single(await _service.ScanAsync());

        Assert.Equal("Steam", app.Name);
    }

    [Fact]
    public async Task A_record_of_a_Windows_component_is_never_listed()
    {
        var security = _host.Add(2000, "SecurityHealthSystray", path: @"C:\Windows\System32\SecurityHealthSystray.exe");
        _records.Add("1", security.ExePath!, "Windows Security");
        _shell.AddIcon(0x100, 2000, 1, Spot);
        _icons.Icons.Add(new TrayIcon(0, "Windows Security - no actions needed", Bounds: Spot));

        Assert.Empty(await _service.ScanAsync());
    }

    [Fact]
    public async Task An_icon_no_program_explains_is_listed_to_click_but_not_to_end()
    {
        _icons.Icons.Add(new TrayIcon(0, "Mystery tool", Bounds: Spot));

        var app = Assert.Single(await _service.ScanAsync());

        Assert.False(app.CanControl);
        Assert.Equal(TrayAppState.Unidentified, app.State);
        Assert.False(app.CanEnd);
        Assert.False(await _service.EndAsync(app));
        Assert.Empty(_host.Killed);
    }

    [Fact]
    public async Task Clicking_passes_the_icon_reference_and_name_to_the_invoker()
    {
        var steam = _host.Add(2000, "steam");
        _records.Add("1", steam.ExePath!, "Steam");
        var reference = _shell.AddIcon(0x100, 2000, 1, Spot);
        var app = Assert.Single(await _service.ScanAsync());

        Assert.True(await _service.ClickIconAsync(app, TrayClick.Secondary));

        Assert.Equal((reference, "Steam", TrayClick.Secondary), Assert.Single(_invoker.Clicks));
    }

    [Fact]
    public async Task A_pinned_app_with_no_icon_cannot_be_clicked()
    {
        var pinned = new TrayApp { ProcessName = "zoom", Name = "Zoom", ExePath = @"C:\Zoom\Zoom.exe", HasIcon = false };

        Assert.False(await _service.ClickIconAsync(pinned, TrayClick.Primary));
        Assert.Empty(_invoker.Clicks);
    }

    [Fact]
    public async Task Unreadable_records_fall_back_to_what_UI_Automation_shows()
    {
        var store = new ThrowingStore();
        var service = new TrayAppService(_icons, _host, TestSystem.Guard, _shell, store);
        _host.Add(2000, "Discord");
        _icons.Icons.Add(new TrayIcon(2000, "Discord"));

        Assert.Single(await service.ScanAsync());
    }

    private sealed class ThrowingStore : TraysFuneral.Core.Abstractions.INotifyIconStore
    {
        public bool HasPerIconSettings => true;

        public event EventHandler? Changed
        {
            add { }
            remove { }
        }

        public IReadOnlyList<NotifyIconRecord> ReadIcons() => throw new UnauthorizedAccessException();

        public void WritePromoted(string id, int? value) => throw new UnauthorizedAccessException();

        public int? ReadAutoTray() => null;

        public void WriteAutoTray(int? value)
        {
        }
    }
}
