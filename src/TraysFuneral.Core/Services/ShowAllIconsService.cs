using System.Diagnostics;
using System.Security;
using TraysFuneral.Core.Abstractions;

namespace TraysFuneral.Core.Services;

/// <summary>
/// "Show all icons": puts every app's icon on the taskbar instead of in the hidden icons flyout, with the setting
/// Windows itself uses, and puts everything back when turned off.
/// <list type="bullet">
/// <item>Windows 11: sets IsPromoted to 1 in each icon's NotifyIconSettings record, as Settings, Taskbar does per app.
/// The value each record had before is saved first, and only icons that appear later are promoted while the switch is
/// on, so an icon the user hides again in Settings stays hidden. Turning off writes the saved values back.</item>
/// <item>Windows 10: sets EnableAutoTray to 0, the "Always show all icons" check box, and restores the old value.</item>
/// </list>
/// </summary>
public sealed class ShowAllIconsService
{
    private readonly INotifyIconStore _store;
    private readonly SettingsService _settings;
    private readonly Lock _gate = new();

    /// <summary>Creates the service and starts promoting new icons whenever Windows records one, while the switch is on.</summary>
    public ShowAllIconsService(INotifyIconStore store, SettingsService settings)
    {
        _store = store;
        _settings = settings;
        _store.Changed += (_, _) => PromoteNewIcons();
    }

    /// <summary>Gets whether the switch is on.</summary>
    public bool IsOn => _settings.Current.ShowAllIcons;

    /// <summary>Gets whether Windows keeps a setting per icon (Windows 11) rather than one for all (Windows 10).</summary>
    public bool UsesPerIconSettings => _store.HasPerIconSettings;

    /// <summary>Turns the switch on or off.</summary>
    /// <returns>False when Windows refused the change; the switch then keeps its old state.</returns>
    public Task<bool> SetAsync(bool on) => Task.Run(() => on ? TurnOn() : TurnOff());

    /// <summary>
    /// While the switch is on, promotes icons Windows recorded since the last time (for example while the app was not
    /// running). Called at start and whenever Windows adds a record.
    /// </summary>
    public void PromoteNewIcons()
    {
        lock (_gate)
        {
            if (!IsOn || !_store.HasPerIconSettings)
                return;

            try
            {
                var prior = new Dictionary<string, int?>(_settings.Current.PriorPromotions);
                var added = false;
                foreach (var record in _store.ReadIcons())
                {
                    if (prior.ContainsKey(record.Id))
                        continue;

                    prior[record.Id] = record.IsPromoted;
                    added = true;
                    if (record.IsPromoted != 1)
                        _store.WritePromoted(record.Id, 1);
                }

                if (added)
                    _settings.Update(s => s.PriorPromotions = prior);
            }
            catch (Exception ex) when (IsAccessError(ex))
            {
                Debug.WriteLine($"Could not promote new tray icons: {ex.Message}");
            }
        }
    }

    private bool TurnOn()
    {
        lock (_gate)
        {
            if (IsOn)
                return true;

            var written = new List<string>();
            var autoTrayWritten = false;
            try
            {
                if (_store.HasPerIconSettings)
                {
                    // Save first, so the values can be put back even if the app stops part way.
                    var prior = _store.ReadIcons().ToDictionary(r => r.Id, r => r.IsPromoted);
                    _settings.Update(s =>
                    {
                        s.PriorPromotions = prior;
                        s.ShowAllIcons = true;
                    });
                    foreach (var (id, value) in prior)
                    {
                        if (value == 1)
                            continue;
                        _store.WritePromoted(id, 1);
                        written.Add(id);
                    }
                }
                else
                {
                    var before = _store.ReadAutoTray();
                    _settings.Update(s =>
                    {
                        s.HasPriorAutoTray = true;
                        s.PriorAutoTray = before;
                        s.ShowAllIcons = true;
                    });
                    _store.WriteAutoTray(0);
                    autoTrayWritten = true;
                }

                return true;
            }
            catch (Exception ex) when (IsAccessError(ex))
            {
                Debug.WriteLine($"Could not show all tray icons: {ex.Message}");
                Undo(written, autoTrayWritten);
                return false;
            }
        }
    }

    /// <summary>Puts back what a failed <see cref="TurnOn"/> wrote, and leaves the switch off.</summary>
    private void Undo(List<string> written, bool autoTrayWritten)
    {
        var settings = _settings.Current;
        try
        {
            foreach (var id in written)
                _store.WritePromoted(id, settings.PriorPromotions.GetValueOrDefault(id));
            if (autoTrayWritten)
                _store.WriteAutoTray(settings.PriorAutoTray);
        }
        catch (Exception ex) when (IsAccessError(ex))
        {
            Debug.WriteLine($"Could not undo it either: {ex.Message}");
        }

        _settings.Update(s =>
        {
            s.PriorPromotions = [];
            s.HasPriorAutoTray = false;
            s.PriorAutoTray = null;
            s.ShowAllIcons = false;
        });
    }

    private bool TurnOff()
    {
        lock (_gate)
        {
            if (!IsOn)
                return true;

            try
            {
                Restore();
                return true;
            }
            catch (Exception ex) when (IsAccessError(ex))
            {
                Debug.WriteLine($"Could not put the tray icons back: {ex.Message}");
                return false;
            }
        }
    }

    /// <summary>Writes back every saved value, then forgets them. Values that were already 1 are left alone.</summary>
    private void Restore()
    {
        var settings = _settings.Current;
        foreach (var (id, value) in settings.PriorPromotions)
        {
            if (value != 1)
                _store.WritePromoted(id, value);
        }

        if (settings.HasPriorAutoTray)
            _store.WriteAutoTray(settings.PriorAutoTray);

        _settings.Update(s =>
        {
            s.PriorPromotions = [];
            s.HasPriorAutoTray = false;
            s.PriorAutoTray = null;
            s.ShowAllIcons = false;
        });
    }

    private static bool IsAccessError(Exception ex)
        => ex is UnauthorizedAccessException or SecurityException or IOException;
}
