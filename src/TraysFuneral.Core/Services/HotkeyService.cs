using TraysFuneral.Core.Abstractions;
using TraysFuneral.Core.Models;

namespace TraysFuneral.Core.Services;

/// <summary>What happened when the user changed the shortcut.</summary>
public enum HotkeyChange
{
    /// <summary>The new shortcut is registered and saved.</summary>
    Changed,

    /// <summary>The shortcut was already the one in use.</summary>
    Unchanged,

    /// <summary>The shortcut is turned off.</summary>
    Removed,

    /// <summary>The shortcut needs a key and Windows, Ctrl or Alt.</summary>
    Invalid,

    /// <summary>Another app already uses it; the old shortcut stays.</summary>
    Conflict,
}

/// <summary>The global shortcut that opens the hub: registers the saved one, and changes it with a conflict check.</summary>
public sealed class HotkeyService(IHotkeyRegistrar registrar, SettingsService settings)
{
    /// <summary>Raised on the UI thread when the shortcut is pressed.</summary>
    public event EventHandler? Pressed
    {
        add => registrar.Pressed += value;
        remove => registrar.Pressed -= value;
    }

    /// <summary>Gets the shortcut that is registered, or null when none is.</summary>
    public Hotkey? Current { get; private set; }

    /// <summary>Gets the saved shortcut that could not be registered because another app has it, if any.</summary>
    public Hotkey? Blocked { get; private set; }

    /// <summary>Gets the saved shortcut, or null when it is turned off.</summary>
    public Hotkey? Saved => Hotkey.TryParse(settings.Current.Hotkey);

    /// <summary>Registers the saved shortcut. Called once at start.</summary>
    /// <returns>False when another app has it.</returns>
    public bool RegisterSaved()
    {
        var saved = Saved;
        if (saved is null)
        {
            registrar.Unregister();
            Current = null;
            Blocked = null;
            return true;
        }

        var ok = registrar.TryRegister(saved);
        Current = ok ? saved : null;
        Blocked = ok ? null : saved;
        return ok;
    }

    /// <summary>Replaces the shortcut with <paramref name="hotkey"/>, or turns it off when null.</summary>
    public HotkeyChange Change(Hotkey? hotkey)
    {
        if (hotkey is null)
        {
            registrar.Unregister();
            Current = null;
            Blocked = null;
            settings.Update(s => s.Hotkey = "");
            return HotkeyChange.Removed;
        }

        if (!hotkey.IsValid)
            return HotkeyChange.Invalid;

        if (hotkey == Current)
            return HotkeyChange.Unchanged;

        if (!registrar.TryRegister(hotkey))
        {
            // Put the old one back, so a failed change never leaves the user without a shortcut.
            if (Current is { } old && !registrar.TryRegister(old))
                Current = null;
            return HotkeyChange.Conflict;
        }

        Current = hotkey;
        Blocked = null;
        settings.Update(s => s.Hotkey = hotkey.ToString());
        return HotkeyChange.Changed;
    }
}
