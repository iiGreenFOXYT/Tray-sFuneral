using TraysFuneral.Core.Models;

namespace TraysFuneral.Core.Abstractions;

/// <summary>A system-wide shortcut (RegisterHotKey). At most one is registered at a time.</summary>
public interface IHotkeyRegistrar
{
    /// <summary>Raised on the UI thread when the registered shortcut is pressed.</summary>
    event EventHandler? Pressed;

    /// <summary>
    /// Registers <paramref name="hotkey"/> in place of the current one. Fails, leaving nothing registered, when
    /// another app already has the same shortcut.
    /// </summary>
    bool TryRegister(Hotkey hotkey);

    /// <summary>Removes the registered shortcut, if any.</summary>
    void Unregister();
}
