using System.Globalization;

namespace TraysFuneral.Core.Models;

/// <summary>Modifier keys of a global shortcut. Values match the MOD_ flags RegisterHotKey takes.</summary>
[Flags]
public enum HotkeyModifiers
{
    /// <summary>No modifier.</summary>
    None = 0,

    /// <summary>Alt.</summary>
    Alt = 0x1,

    /// <summary>Ctrl.</summary>
    Control = 0x2,

    /// <summary>Shift.</summary>
    Shift = 0x4,

    /// <summary>The Windows key.</summary>
    Windows = 0x8,
}

/// <summary>
/// A global shortcut that opens the hub, written like "Win+Alt+A". The key is a letter, a digit, F1 to F12 or Space.
/// </summary>
/// <param name="Modifiers">The modifier keys.</param>
/// <param name="Key">The key's name as written: "A" to "Z", "0" to "9", "F1" to "F12" or "Space".</param>
public sealed record Hotkey(HotkeyModifiers Modifiers, string Key)
{
    /// <summary>
    /// The default: Windows+Alt+A. Not one of the Windows+Alt shortcuts Windows, Xbox Game Bar, PowerToys or OneNote
    /// document (docs/research/tray-replacement-2026-12.md, section 4).
    /// </summary>
    public static Hotkey Default { get; } = new(HotkeyModifiers.Windows | HotkeyModifiers.Alt, "A");

    /// <summary>Every key the settings page offers, in order.</summary>
    public static IReadOnlyList<string> Keys { get; } =
    [
        .. Enumerable.Range('A', 26).Select(c => ((char)c).ToString()),
        .. Enumerable.Range(0, 10).Select(d => d.ToString(CultureInfo.InvariantCulture)),
        .. Enumerable.Range(1, 12).Select(f => "F" + f.ToString(CultureInfo.InvariantCulture)),
        "Space",
    ];

    /// <summary>Gets the Windows virtual-key code for <see cref="Key"/>, or 0 when the key is not one of <see cref="Keys"/>.</summary>
    public int VirtualKey => Key switch
    {
        "Space" => 0x20,
        [var c] when c is >= 'A' and <= 'Z' or >= '0' and <= '9' => c,
        ['F', .. var n] when int.TryParse(n, NumberStyles.None, CultureInfo.InvariantCulture, out var f) && f is >= 1 and <= 12 => 0x6F + f,
        _ => 0,
    };

    /// <summary>
    /// Gets whether the shortcut can be registered: a known key and at least one of Windows, Ctrl or Alt
    /// (Shift alone would take a key away from typing).
    /// </summary>
    public bool IsValid => VirtualKey != 0 && (Modifiers & (HotkeyModifiers.Windows | HotkeyModifiers.Control | HotkeyModifiers.Alt)) != 0;

    /// <summary>Writes the shortcut as "Win+Ctrl+Alt+Shift+Key", which <see cref="TryParse"/> reads back.</summary>
    public override string ToString()
    {
        var parts = new List<string>();
        if (Modifiers.HasFlag(HotkeyModifiers.Windows))
            parts.Add("Win");
        if (Modifiers.HasFlag(HotkeyModifiers.Control))
            parts.Add("Ctrl");
        if (Modifiers.HasFlag(HotkeyModifiers.Alt))
            parts.Add("Alt");
        if (Modifiers.HasFlag(HotkeyModifiers.Shift))
            parts.Add("Shift");
        parts.Add(Key);
        return string.Join('+', parts);
    }

    /// <summary>Reads a shortcut written by <see cref="ToString"/>. Returns null for anything else, or an invalid shortcut.</summary>
    public static Hotkey? TryParse(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
            return null;

        var modifiers = HotkeyModifiers.None;
        string? key = null;
        foreach (var raw in text.Split('+', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
        {
            var part = raw.ToUpperInvariant();
            switch (part)
            {
                case "WIN" or "WINDOWS":
                    modifiers |= HotkeyModifiers.Windows;
                    break;
                case "CTRL" or "CONTROL":
                    modifiers |= HotkeyModifiers.Control;
                    break;
                case "ALT":
                    modifiers |= HotkeyModifiers.Alt;
                    break;
                case "SHIFT":
                    modifiers |= HotkeyModifiers.Shift;
                    break;
                default:
                    if (key is not null)
                        return null;
                    key = part == "SPACE" ? "Space" : part;
                    break;
            }
        }

        if (key is null)
            return null;

        var hotkey = new Hotkey(modifiers, key);
        return hotkey.IsValid ? hotkey : null;
    }
}
