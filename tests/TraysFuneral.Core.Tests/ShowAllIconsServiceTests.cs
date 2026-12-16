using TraysFuneral.Core.Services;
using TraysFuneral.Core.Tests.Fakes;

namespace TraysFuneral.Core.Tests;

public class ShowAllIconsServiceTests
{
    private readonly FakeNotifyIconStore _store = new();
    private readonly FakeSettingsFile _file = new();
    private readonly SettingsService _settings;
    private readonly ShowAllIconsService _service;

    public ShowAllIconsServiceTests()
    {
        _settings = new SettingsService(_file);
        _service = new ShowAllIconsService(_store, _settings);
        _store.Add("hidden", @"C:\A\a.exe", "A", promoted: 0);
        _store.Add("unset", @"C:\B\b.exe", "B", promoted: null);
        _store.Add("shown", @"C:\C\c.exe", "C", promoted: 1);
    }

    [Fact]
    public async Task Turning_on_promotes_every_icon_and_saves_what_each_had()
    {
        Assert.True(await _service.SetAsync(true));

        Assert.All(_store.Records, r => Assert.Equal(1, r.IsPromoted));
        Assert.True(_service.IsOn);
        Assert.Equal(new Dictionary<string, int?> { ["hidden"] = 0, ["unset"] = null, ["shown"] = 1 }, _settings.Current.PriorPromotions);
    }

    [Fact]
    public async Task Turning_off_puts_back_exactly_what_Windows_had()
    {
        await _service.SetAsync(true);

        Assert.True(await _service.SetAsync(false));

        Assert.Equal(0, _store.Promoted("hidden"));
        Assert.Null(_store.Promoted("unset"));
        Assert.Equal(1, _store.Promoted("shown"));
        Assert.False(_service.IsOn);
        Assert.Empty(_settings.Current.PriorPromotions);
    }

    [Fact]
    public async Task The_saved_values_survive_a_restart_of_the_app()
    {
        await _service.SetAsync(true);

        var reloaded = new ShowAllIconsService(_store, new SettingsService(_file));
        await reloaded.SetAsync(false);

        Assert.Equal(0, _store.Promoted("hidden"));
    }

    [Fact]
    public async Task A_new_icon_is_promoted_while_on_and_put_back_when_off()
    {
        await _service.SetAsync(true);

        _store.Add("new", @"C:\D\d.exe", "D", promoted: null);
        _store.RaiseChanged();
        Assert.Equal(1, _store.Promoted("new"));

        await _service.SetAsync(false);
        Assert.Null(_store.Promoted("new"));
    }

    [Fact]
    public async Task An_icon_the_user_hides_again_in_Settings_stays_hidden()
    {
        await _service.SetAsync(true);

        _store.WritePromoted("hidden", 0); // The user hid it in Settings, Taskbar.
        _store.RaiseChanged();

        Assert.Equal(0, _store.Promoted("hidden"));
    }

    [Fact]
    public async Task Nothing_changes_while_off()
    {
        _store.Add("new", @"C:\D\d.exe", "D", promoted: null);
        _store.RaiseChanged();

        Assert.Null(_store.Promoted("new"));
        Assert.Equal(0, _store.Promoted("hidden"));
        Assert.Equal(0, _file.Writes);
        await Task.CompletedTask;
    }

    [Fact]
    public async Task A_refused_write_leaves_the_switch_off_and_the_icons_as_they_were()
    {
        _store.WritesDenied = true;

        Assert.False(await _service.SetAsync(true));

        Assert.False(_service.IsOn);
        Assert.Equal(0, _store.Promoted("hidden"));
    }

    [Fact]
    public async Task On_Windows_10_it_uses_EnableAutoTray_and_restores_it()
    {
        _store.HasPerIconSettings = false;
        _store.AutoTray = 1;

        await _service.SetAsync(true);
        Assert.Equal(0, _store.AutoTray);

        await _service.SetAsync(false);
        Assert.Equal(1, _store.AutoTray);
    }

    [Fact]
    public async Task On_Windows_10_an_unset_EnableAutoTray_is_deleted_again()
    {
        _store.HasPerIconSettings = false;

        await _service.SetAsync(true);
        await _service.SetAsync(false);

        Assert.Null(_store.AutoTray);
        Assert.True(_store.AutoTrayWritten);
    }
}
