using TraysFuneral.Core.Models;
using TraysFuneral.Core.Services;
using TraysFuneral.Core.Tests.Fakes;

namespace TraysFuneral.Core.Tests;

public class HotkeyTests
{
    [Theory]
    [InlineData("Win+Alt+A", HotkeyModifiers.Windows | HotkeyModifiers.Alt, "A", 0x41)]
    [InlineData("ctrl+shift+F12", HotkeyModifiers.Control | HotkeyModifiers.Shift, "F12", 0x7B)]
    [InlineData("Win+Space", HotkeyModifiers.Windows, "Space", 0x20)]
    [InlineData("Alt+7", HotkeyModifiers.Alt, "7", 0x37)]
    public void Parses_what_it_writes(string text, HotkeyModifiers modifiers, string key, int virtualKey)
    {
        var hotkey = Hotkey.TryParse(text);

        Assert.Equal(new Hotkey(modifiers, key), hotkey);
        Assert.Equal(virtualKey, hotkey!.VirtualKey);
        Assert.Equal(hotkey, Hotkey.TryParse(hotkey.ToString()));
    }

    [Theory]
    [InlineData("")]
    [InlineData(null)]
    [InlineData("A")]
    [InlineData("Shift+A")]
    [InlineData("Win+Alt")]
    [InlineData("Win+A+B")]
    [InlineData("Win+F13")]
    [InlineData("Win+Tab")]
    public void Refuses_shortcuts_that_cannot_be_registered(string? text)
        => Assert.Null(Hotkey.TryParse(text));

    [Fact]
    public void The_default_is_Win_Alt_A_and_every_offered_key_is_valid()
    {
        Assert.Equal("Win+Alt+A", Hotkey.Default.ToString());
        Assert.All(Hotkey.Keys, k => Assert.True(new Hotkey(HotkeyModifiers.Windows, k).IsValid, k));
        Assert.Equal(26 + 10 + 12 + 1, Hotkey.Keys.Count);
    }

    [Fact]
    public void Registers_the_saved_shortcut_at_start()
    {
        var registrar = new FakeHotkeyRegistrar();
        var service = new HotkeyService(registrar, new SettingsService(new FakeSettingsFile()));

        Assert.True(service.RegisterSaved());

        Assert.Equal(Hotkey.Default, registrar.Registered);
        Assert.Equal(Hotkey.Default, service.Current);
    }

    [Fact]
    public void A_saved_shortcut_another_app_has_is_reported_as_blocked()
    {
        var registrar = new FakeHotkeyRegistrar();
        registrar.Taken.Add(Hotkey.Default);
        var service = new HotkeyService(registrar, new SettingsService(new FakeSettingsFile()));

        Assert.False(service.RegisterSaved());

        Assert.Null(service.Current);
        Assert.Equal(Hotkey.Default, service.Blocked);
    }

    [Fact]
    public void A_change_to_a_taken_shortcut_keeps_the_old_one_registered_and_saved()
    {
        var registrar = new FakeHotkeyRegistrar();
        var file = new FakeSettingsFile();
        var service = new HotkeyService(registrar, new SettingsService(file));
        service.RegisterSaved();
        var taken = new Hotkey(HotkeyModifiers.Windows | HotkeyModifiers.Alt, "R");
        registrar.Taken.Add(taken);

        Assert.Equal(HotkeyChange.Conflict, service.Change(taken));

        Assert.Equal(Hotkey.Default, registrar.Registered);
        Assert.Equal(Hotkey.Default, service.Current);
        Assert.Equal("Win+Alt+A", new SettingsService(file).Current.Hotkey);
    }

    [Fact]
    public void A_free_shortcut_is_registered_and_saved()
    {
        var registrar = new FakeHotkeyRegistrar();
        var file = new FakeSettingsFile();
        var service = new HotkeyService(registrar, new SettingsService(file));
        var next = new Hotkey(HotkeyModifiers.Control | HotkeyModifiers.Alt, "T");

        Assert.Equal(HotkeyChange.Changed, service.Change(next));
        Assert.Equal(HotkeyChange.Unchanged, service.Change(next));

        Assert.Equal(next, registrar.Registered);
        Assert.Equal("Ctrl+Alt+T", new SettingsService(file).Current.Hotkey);
    }

    [Fact]
    public void Removing_the_shortcut_unregisters_and_saves_it_off()
    {
        var registrar = new FakeHotkeyRegistrar();
        var file = new FakeSettingsFile();
        var service = new HotkeyService(registrar, new SettingsService(file));
        service.RegisterSaved();

        Assert.Equal(HotkeyChange.Removed, service.Change(null));

        Assert.Null(registrar.Registered);
        Assert.Null(new HotkeyService(registrar, new SettingsService(file)).Saved);
        Assert.Equal(HotkeyChange.Invalid, service.Change(new Hotkey(HotkeyModifiers.Shift, "A")));
    }
}
