using System.Diagnostics;
using System.Text.Json;
using TraysFuneral.Core.Abstractions;
using TraysFuneral.Core.Models;

namespace TraysFuneral.Core.Services;

/// <summary>
/// Loads <see cref="AppSettings"/> from the settings file once and saves every change. A missing or unreadable file
/// gives the defaults; nothing here throws.
/// </summary>
public sealed class SettingsService(ISettingsFile file)
{
    private static readonly JsonSerializerOptions Options = new() { WriteIndented = true };
    private readonly Lock _gate = new();
    private AppSettings? _current;

    /// <summary>Gets the settings. Change them only through <see cref="Update"/>, so they are saved.</summary>
    public AppSettings Current
    {
        get
        {
            lock (_gate)
                return _current ??= Load();
        }
    }

    /// <summary>Applies <paramref name="change"/> and saves the result.</summary>
    public void Update(Action<AppSettings> change)
    {
        lock (_gate)
        {
            _current ??= Load();
            change(_current);
            Save(_current);
        }
    }

    private AppSettings Load()
    {
        try
        {
            var text = file.Read();
            var settings = string.IsNullOrWhiteSpace(text) ? null : JsonSerializer.Deserialize<AppSettings>(text, Options);
            return Normalize(settings ?? new AppSettings());
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException or NotSupportedException)
        {
            Debug.WriteLine($"Settings could not be read, using the defaults: {ex.Message}");
            return new AppSettings();
        }
    }

    private void Save(AppSettings settings)
    {
        try
        {
            file.Write(JsonSerializer.Serialize(settings, Options));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Debug.WriteLine($"Settings could not be saved: {ex.Message}");
        }
    }

    /// <summary>A file edited by hand may hold nulls where lists belong.</summary>
    private static AppSettings Normalize(AppSettings settings)
    {
        settings.Hotkey ??= "";
        settings.PriorPromotions ??= [];
        settings.Pinned = (settings.Pinned ?? []).Where(p => p is not null && !string.IsNullOrWhiteSpace(p.ExePath)).ToList();
        if (!Enum.IsDefined(settings.UpdateChannel))
            settings.UpdateChannel = UpdateChannel.Stable;
        return settings;
    }
}
