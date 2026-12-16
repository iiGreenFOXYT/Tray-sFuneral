using TraysFuneral.Core.Abstractions;
using TraysFuneral.Core.Models;

namespace TraysFuneral.Core.Tests.Fakes;

/// <summary>Records the icons that were clicked.</summary>
internal sealed class FakeTrayIconInvoker : ITrayIconInvoker
{
    public List<(TrayIconRef? Icon, string? Name, TrayClick Click)> Clicks { get; } = [];

    public bool Succeeds { get; set; } = true;

    public Task<bool> ClickAsync(TrayIconRef? icon, string? name, TrayClick click, CancellationToken cancellationToken)
    {
        Clicks.Add((icon, name, click));
        return Task.FromResult(Succeeds);
    }
}

/// <summary>A settings file in memory.</summary>
internal sealed class FakeSettingsFile : ISettingsFile
{
    public string? Text { get; set; }

    public int Writes { get; private set; }

    public bool ReadThrows { get; set; }

    public string? Read() => ReadThrows ? throw new IOException("locked") : Text;

    public void Write(string text)
    {
        Text = text;
        Writes++;
    }
}

/// <summary>Accepts any shortcut except those in <see cref="Taken"/>.</summary>
internal sealed class FakeHotkeyRegistrar : IHotkeyRegistrar
{
    public HashSet<Hotkey> Taken { get; } = [];

    public Hotkey? Registered { get; private set; }

    public event EventHandler? Pressed;

    public bool TryRegister(Hotkey hotkey)
    {
        Registered = null;
        if (Taken.Contains(hotkey))
            return false;

        Registered = hotkey;
        return true;
    }

    public void Unregister() => Registered = null;

    public void Press() => Pressed?.Invoke(this, EventArgs.Empty);
}

/// <summary>Remembers the last keep-awake request.</summary>
internal sealed class FakeKeepAwake : IKeepAwake
{
    public bool On { get; private set; }

    public void Set(bool on) => On = on;
}

/// <summary>Records the Windows tools opened.</summary>
internal sealed class FakeSystemLauncher : ISystemLauncher
{
    public List<SystemTool> Launched { get; } = [];

    public bool Succeeds { get; set; } = true;

    public bool Launch(SystemTool tool)
    {
        Launched.Add(tool);
        return Succeeds;
    }
}

/// <summary>Starting at sign-in, in memory.</summary>
internal sealed class FakeSelfStartup : ISelfStartup
{
    public SelfStartupState State { get; set; } = SelfStartupState.Disabled;

    public Task<SelfStartupState> GetStateAsync() => Task.FromResult(State);

    public Task<SelfStartupState> SetAsync(bool enabled)
    {
        if (State is SelfStartupState.Enabled or SelfStartupState.Disabled)
            State = enabled ? SelfStartupState.Enabled : SelfStartupState.Disabled;
        return Task.FromResult(State);
    }
}
