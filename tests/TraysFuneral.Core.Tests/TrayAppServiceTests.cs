using TraysFuneral.Core.Models;
using TraysFuneral.Core.Services;
using TraysFuneral.Core.Tests.Fakes;

namespace TraysFuneral.Core.Tests;

public class TrayAppServiceTests
{
    private readonly FakeTrayIconSource _icons = new();
    private readonly FakeProcessHost _host = new();
    private readonly TrayAppService _service;

    public TrayAppServiceTests() => _service = new TrayAppService(_icons, _host, TestSystem.Guard);

    [Fact]
    public async Task Scan_lists_one_app_per_process()
    {
        _host.Add(2000, "Discord");
        _icons.Icons.AddRange([new TrayIcon(2000, "Discord"), new TrayIcon(2000, "Discord - 3 unread")]);

        var app = Assert.Single(await _service.ScanAsync());

        Assert.Equal(2000, app.Pid);
        Assert.Equal("Discord", app.Name);
        Assert.Equal("Discord", app.ProcessName);
        Assert.Equal(FakeProcessHost.Started, app.StartTime);
        Assert.True(app.IsRunning);
        Assert.False(app.IsSelected);
    }

    [Fact]
    public async Task Scan_leaves_out_protected_unknown_and_hidden_processes()
    {
        _host.Add(2001, "explorer", path: @"C:\Windows\explorer.exe");
        _host.Add(2002, "OtherUser", session: 2);
        _host.Add(2003, "WhatsApp");
        _host.Add(TestSystem.AppPid, "TraysFuneral");
        _icons.Icons.AddRange([
            new TrayIcon(0, "WhatsApp Beta"),
            new TrayIcon(2001, "Volume"),
            new TrayIcon(2002, "Other user"),
            new TrayIcon(2003, "WhatsApp"),
            new TrayIcon(2004, "Exited"),
            new TrayIcon(TestSystem.AppPid, "Tray's Funeral"),
        ]);

        Assert.Empty(await _service.ScanAsync());
    }

    [Fact]
    public async Task Scan_names_an_app_by_tooltip_then_description_then_process_name()
    {
        var longTooltip = new string('x', 100);
        _host.Add(2000, "steam");
        _host.Add(2001, "obs64");
        _host.Descriptions[@"C:\Program Files\steam\steam.exe"] = "Steam Client";
        _icons.Icons.AddRange([new TrayIcon(2000, longTooltip), new TrayIcon(2001, null)]);

        var apps = await _service.ScanAsync();

        Assert.Equal(new[] { "Steam Client", "obs64" }, apps.Select(a => a.Name));
    }

    [Fact]
    public async Task Scan_reads_the_memory_of_each_app()
    {
        _host.Add(2000, "Discord", memory: 300L * 1024 * 1024);
        _icons.Icons.Add(new TrayIcon(2000, "Discord"));

        var app = Assert.Single(await _service.ScanAsync());

        Assert.Equal(300L * 1024 * 1024, app.MemoryBytes);
    }

    [Fact]
    public async Task Restart_ends_the_app_and_starts_it_again()
    {
        var app = await ScanOneAsync();

        Assert.Equal(RestartResult.Restarted, await _service.RestartAsync(app));
        Assert.Equal(2000, Assert.Single(_host.Killed).Pid);
        Assert.Equal(new[] { app.ExePath }, _host.StartedPaths);
        Assert.NotEqual(2000, app.Pid);
    }

    [Fact]
    public async Task Restart_starts_nothing_when_the_app_will_not_end()
    {
        var app = await ScanOneAsync();
        _host.KillSucceeds = false;

        Assert.Equal(RestartResult.NotEnded, await _service.RestartAsync(app));
        Assert.Empty(_host.StartedPaths);
    }

    [Fact]
    public async Task Restart_never_ends_a_process_that_became_protected()
    {
        var app = await ScanOneAsync();
        _host.Processes[2000] = _host.Processes[2000] with { SessionId = 0 };

        Assert.Equal(RestartResult.NotEnded, await _service.RestartAsync(app));
        Assert.Empty(_host.Killed);
        Assert.Empty(_host.StartedPaths);
    }

    [Fact]
    public async Task Restart_reports_an_app_that_ended_and_did_not_start()
    {
        var app = await ScanOneAsync();
        _host.StartSucceeds = false;

        Assert.Equal(RestartResult.NotStarted, await _service.RestartAsync(app));
        Assert.Single(_host.Killed);
    }

    [Fact]
    public async Task End_kills_a_running_app()
    {
        var app = await ScanOneAsync();

        Assert.True(await _service.EndAsync(app));
        Assert.Equal(2000, Assert.Single(_host.Killed).Pid);
    }

    [Fact]
    public async Task End_reports_a_process_that_will_not_exit()
    {
        var app = await ScanOneAsync();
        _host.KillSucceeds = false;

        Assert.False(await _service.EndAsync(app));
    }

    [Fact]
    public async Task End_never_touches_a_reused_process_id()
    {
        var app = await ScanOneAsync();
        _host.Processes[2000] = _host.Processes[2000] with { StartTime = FakeProcessHost.Started.AddMinutes(5) };

        Assert.True(await _service.EndAsync(app));
        Assert.Empty(_host.Killed);
    }

    [Fact]
    public async Task End_never_touches_a_process_id_now_used_by_another_program()
    {
        var app = await ScanOneAsync();
        _host.Add(2000, "Notepad");

        Assert.True(await _service.EndAsync(app));
        Assert.Empty(_host.Killed);
    }

    [Fact]
    public async Task End_succeeds_when_the_app_already_exited()
    {
        var app = await ScanOneAsync();
        _host.Processes.Clear();

        Assert.True(await _service.EndAsync(app));
        Assert.Empty(_host.Killed);
    }

    [Fact]
    public async Task End_refuses_a_process_that_became_protected()
    {
        var app = await ScanOneAsync();
        _host.Processes[2000] = _host.Processes[2000] with { SessionId = 0 };

        Assert.False(await _service.EndAsync(app));
        Assert.Empty(_host.Killed);
    }

    [Fact]
    public async Task Start_records_the_new_process()
    {
        var app = await ScanOneAsync();

        Assert.True(await _service.StartAsync(app));
        Assert.Equal(new[] { app.ExePath }, _host.StartedPaths);
        Assert.NotEqual(2000, app.Pid);
        Assert.Equal(FakeProcessHost.Started.AddHours(1), app.StartTime);
    }

    [Fact]
    public async Task Start_reports_a_program_that_did_not_start()
    {
        var app = await ScanOneAsync();
        _host.StartSucceeds = false;

        Assert.False(await _service.StartAsync(app));
        Assert.Equal(2000, app.Pid);
    }

    private async Task<TrayApp> ScanOneAsync()
    {
        _host.Add(2000, "Discord");
        _icons.Icons.Add(new TrayIcon(2000, "Discord"));
        return Assert.Single(await _service.ScanAsync());
    }
}
