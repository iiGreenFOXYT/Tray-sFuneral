using TraysFuneral.Core.Models;
using TraysFuneral.Core.Safety;
using TraysFuneral.Core.Services;
using TraysFuneral.Core.Tests.Fakes;

namespace TraysFuneral.Core.Tests;

public class StartupServiceTests
{
    private const string Steam = @"""C:\Program Files\Steam\steam.exe"" -silent";
    private static readonly DateTimeOffset Now = new(2026, 12, 16, 10, 0, 0, TimeSpan.Zero);

    private readonly FakeStartupStore _store = new();
    private readonly StartupService _service;

    public StartupServiceTests()
        => _service = new StartupService(_store, TestSystem.Guard, new FakeLocalizer(), new FixedTime(Now));

    [Fact]
    public async Task Load_reads_every_location()
    {
        _store.Run[StartupScope.CurrentUser].Add(new StartupValue("Steam", Steam));
        _store.Run[StartupScope.AllUsers].Add(new StartupValue("Vendor", @"C:\Program Files\Vendor\agent.exe"));
        _store.Legacy.Add(new StartupValue("Old", @"C:\Tools\old.exe"));
        _store.Shortcuts[StartupScope.CurrentUser].Add(new StartupShortcut("Notes.lnk", @"C:\Startup\Notes.lnk"));
        _store.Shortcuts[StartupScope.AllUsers].Add(new StartupShortcut("Shared.lnk", @"C:\Common\Shared.lnk"));

        var entries = await _service.LoadAsync();

        Assert.Equal(
            new[]
            {
                ("Steam", StartupLocation.UserRun, true, "LocationUserRun"),
                ("Vendor", StartupLocation.MachineRun, false, "LocationMachineRun"),
                ("Old", StartupLocation.LegacyDisabled, true, "LocationLegacy"),
                ("Notes", StartupLocation.UserFolder, true, "LocationUserFolder"),
                ("Shared", StartupLocation.CommonFolder, false, "LocationCommonFolder"),
            },
            entries.Select(e => (e.Name, e.Location, e.CanChange, e.Note)));
        Assert.Equal("Notes.lnk", entries[3].ValueName);
        Assert.False(entries[2].IsEnabled);
    }

    [Fact]
    public async Task Load_reads_the_approval_state()
    {
        _store.Run[StartupScope.CurrentUser].AddRange([new StartupValue("On", Steam), new StartupValue("Off", Steam)]);
        _store.Approvals[(StartupScope.CurrentUser, ApprovalList.Run, "Off")] = StartupApproval.Encode(false, Now.UtcDateTime);

        var entries = await _service.LoadAsync();

        Assert.Equal(new[] { true, false }, entries.Select(e => e.IsEnabled));
    }

    [Fact]
    public async Task A_disabled_entry_says_when_it_was_disabled()
    {
        _store.Run[StartupScope.CurrentUser].AddRange([new StartupValue("On", Steam), new StartupValue("Off", Steam)]);
        _store.Approvals[(StartupScope.CurrentUser, ApprovalList.Run, "Off")] = StartupApproval.Encode(false, Now.UtcDateTime);

        var entries = await _service.LoadAsync();

        Assert.Null(entries[0].DisabledAt);
        Assert.Equal("LocationUserRun", entries[0].Note);
        Assert.Equal(Now.UtcDateTime, entries[1].DisabledAt);
        var date = Now.UtcDateTime.ToLocalTime().ToString("d", System.Globalization.CultureInfo.CurrentCulture);
        Assert.Equal($"NoteDisabledOn[LocationUserRun,{date}]", entries[1].Note);
    }

    [Fact]
    public async Task Each_entry_knows_the_file_it_starts()
    {
        _store.Run[StartupScope.CurrentUser].AddRange([
            new StartupValue("Steam", Steam),
            new StartupValue("Relative", "agent.exe --tray"),
        ]);
        _store.Shortcuts[StartupScope.CurrentUser].Add(new StartupShortcut("Notes.lnk", @"C:\Startup\Notes.lnk"));

        var entries = await _service.LoadAsync();

        Assert.Equal(new[] { @"C:\Program Files\Steam\steam.exe", null, @"C:\Startup\Notes.lnk" }, entries.Select(e => e.FilePath));
    }

    [Fact]
    public async Task Windows_components_are_read_only()
    {
        _store.Run[StartupScope.CurrentUser].Add(new StartupValue("Security", @"C:\Windows\system32\SecurityHealthSystray.exe"));
        _store.Shortcuts[StartupScope.CurrentUser].Add(new StartupShortcut("explorer.lnk", @"C:\Startup\explorer.lnk"));

        var entries = await _service.LoadAsync();

        Assert.All(entries, e =>
        {
            Assert.False(e.CanChange);
            Assert.Equal("LocationProtected", e.Note);
        });
    }

    [Fact]
    public async Task A_location_that_cannot_be_read_does_not_hide_the_others()
    {
        _store.Unreadable.Add(StartupScope.AllUsers);
        _store.Run[StartupScope.CurrentUser].Add(new StartupValue("Steam", Steam));

        var entry = Assert.Single(await _service.LoadAsync());

        Assert.Equal("Steam", entry.Name);
    }

    [Theory]
    [InlineData(StartupLocation.UserRun, ApprovalList.Run, "Steam")]
    [InlineData(StartupLocation.UserFolder, ApprovalList.StartupFolder, "Notes.lnk")]
    public async Task Disable_and_enable_write_the_approval_value(StartupLocation location, ApprovalList list, string valueName)
    {
        var entry = Entry(location, valueName);

        Assert.True(await _service.SetEnabledAsync(entry, false));
        var disabled = _store.Approvals[(StartupScope.CurrentUser, list, valueName)];
        Assert.False(StartupApproval.IsEnabled(disabled));
        Assert.Equal(Now.UtcDateTime.ToFileTimeUtc(), BitConverter.ToInt64(disabled, 4));

        Assert.True(await _service.SetEnabledAsync(entry, true));
        Assert.True(_store.IsEnabled(list, valueName));
    }

    [Fact]
    public async Task Enabling_a_legacy_entry_moves_it_back_to_run()
    {
        _store.Legacy.Add(new StartupValue("Old", @"C:\Tools\old.exe"));

        Assert.True(await _service.SetEnabledAsync(Entry(StartupLocation.LegacyDisabled, "Old"), true));

        Assert.Empty(_store.Legacy);
        Assert.Equal("Old", Assert.Single(_store.Run[StartupScope.CurrentUser]).Name);
        Assert.True(_store.IsEnabled(ApprovalList.Run, "Old"));
    }

    [Fact]
    public async Task A_legacy_entry_cannot_be_disabled_again()
        => Assert.False(await _service.SetEnabledAsync(Entry(StartupLocation.LegacyDisabled, "Old"), false));

    [Theory]
    [InlineData(StartupLocation.MachineRun)]
    [InlineData(StartupLocation.CommonFolder)]
    public async Task All_users_entries_never_change(StartupLocation location)
    {
        Assert.False(await _service.SetEnabledAsync(Entry(location, "Vendor"), false));
        Assert.Empty(_store.Approvals);
    }

    [Fact]
    public async Task A_read_only_entry_never_changes()
    {
        Assert.False(await _service.SetEnabledAsync(Entry(StartupLocation.UserRun, "Security", canChange: false), false));
        Assert.Empty(_store.Approvals);
    }

    [Fact]
    public async Task A_denied_write_is_reported_not_thrown()
    {
        _store.WritesDenied = true;

        Assert.False(await _service.SetEnabledAsync(Entry(StartupLocation.UserRun, "Steam"), false));
    }

    private static StartupEntry Entry(StartupLocation location, string valueName, bool canChange = true) => new()
    {
        Name = valueName,
        ValueName = valueName,
        Command = Steam,
        Location = location,
        CanChange = canChange,
        Note = "",
        IsEnabled = true,
    };

    private sealed class FixedTime(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }
}
