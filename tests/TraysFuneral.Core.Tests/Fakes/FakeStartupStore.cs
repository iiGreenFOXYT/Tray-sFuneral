using TraysFuneral.Core.Abstractions;
using TraysFuneral.Core.Models;

namespace TraysFuneral.Core.Tests.Fakes;

/// <summary>In-memory Run keys, Startup folders and StartupApproved values.</summary>
internal sealed class FakeStartupStore : IStartupStore
{
    public Dictionary<StartupScope, List<StartupValue>> Run { get; } = new()
    {
        [StartupScope.CurrentUser] = [],
        [StartupScope.AllUsers] = [],
    };

    public List<StartupValue> Legacy { get; } = [];

    public Dictionary<StartupScope, List<StartupShortcut>> Shortcuts { get; } = new()
    {
        [StartupScope.CurrentUser] = [],
        [StartupScope.AllUsers] = [],
    };

    public Dictionary<(StartupScope Scope, ApprovalList List, string Name), byte[]> Approvals { get; } = new();

    /// <summary>Scopes whose reads throw <see cref="UnauthorizedAccessException"/>.</summary>
    public HashSet<StartupScope> Unreadable { get; } = [];

    /// <summary>When true, every write throws <see cref="UnauthorizedAccessException"/>.</summary>
    public bool WritesDenied { get; set; }

    public IReadOnlyList<StartupValue> ReadRunValues(StartupScope scope)
    {
        ThrowIfUnreadable(scope);
        return [.. Run[scope]];
    }

    public IReadOnlyList<StartupValue> ReadLegacyDisabledValues()
    {
        ThrowIfUnreadable(StartupScope.CurrentUser);
        return [.. Legacy];
    }

    public IReadOnlyList<StartupShortcut> ReadShortcuts(StartupScope scope)
    {
        ThrowIfUnreadable(scope);
        return [.. Shortcuts[scope]];
    }

    public byte[]? ReadApproval(StartupScope scope, ApprovalList list, string name)
        => Approvals.GetValueOrDefault((scope, list, name));

    public void WriteApproval(ApprovalList list, string name, byte[] value)
    {
        ThrowIfWritesDenied();
        Approvals[(StartupScope.CurrentUser, list, name)] = value;
    }

    public bool RestoreLegacyValue(string name)
    {
        ThrowIfWritesDenied();
        var value = Legacy.Find(v => v.Name == name);
        if (value is null)
            return false;

        Legacy.Remove(value);
        Run[StartupScope.CurrentUser].Add(value);
        return true;
    }

    public bool IsEnabled(ApprovalList list, string name)
        => Safety.StartupApproval.IsEnabled(ReadApproval(StartupScope.CurrentUser, list, name));

    private void ThrowIfUnreadable(StartupScope scope)
    {
        if (Unreadable.Contains(scope))
            throw new UnauthorizedAccessException();
    }

    private void ThrowIfWritesDenied()
    {
        if (WritesDenied)
            throw new UnauthorizedAccessException();
    }
}
