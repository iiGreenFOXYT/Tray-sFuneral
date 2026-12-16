using TraysFuneral.Core.Models;

namespace TraysFuneral.Core.Abstractions;

/// <summary>
/// Where Windows keeps startup entries: the Run registry keys, the Startup folders and the
/// StartupApproved values that Task Manager uses. Methods block and may throw
/// <see cref="UnauthorizedAccessException"/>, <see cref="System.Security.SecurityException"/> or <see cref="IOException"/>.
/// </summary>
public interface IStartupStore
{
    /// <summary>Reads the values under ...\CurrentVersion\Run for <paramref name="scope"/>.</summary>
    IReadOnlyList<StartupValue> ReadRunValues(StartupScope scope);

    /// <summary>Reads the values an earlier version of this app moved to Run_TraysFuneralDisabled.</summary>
    IReadOnlyList<StartupValue> ReadLegacyDisabledValues();

    /// <summary>Lists the shortcuts in the Startup folder for <paramref name="scope"/>.</summary>
    IReadOnlyList<StartupShortcut> ReadShortcuts(StartupScope scope);

    /// <summary>Reads a StartupApproved value, or null when there is none.</summary>
    byte[]? ReadApproval(StartupScope scope, ApprovalList list, string name);

    /// <summary>Writes a StartupApproved value for the current user.</summary>
    void WriteApproval(ApprovalList list, string name, byte[] value);

    /// <summary>Moves a value from Run_TraysFuneralDisabled back to the current user's Run key.</summary>
    /// <returns>False when there was no such value.</returns>
    bool RestoreLegacyValue(string name);
}
