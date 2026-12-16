using System.Diagnostics;
using Microsoft.Win32;
using TraysFuneral.Core.Abstractions;
using TraysFuneral.Core.Models;
using Windows.ApplicationModel;

namespace TraysFuneral.Platform;

/// <summary>
/// <see cref="ISelfStartup"/>. The Store build uses its startup task (declared in Package.appxmanifest, off until the
/// user turns it on); the zip build uses this user's Run value "TraysFuneral". Only the app's own entry is ever
/// written or removed. Task Manager and Settings show both, and a user who turns it off there keeps it off.
/// </summary>
public sealed class WindowsSelfStartup : ISelfStartup
{
    private const string TaskId = "TraysFuneralStartup";
    private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string RunValue = "TraysFuneral";

    /// <inheritdoc />
    public async Task<SelfStartupState> GetStateAsync()
    {
        if (IsPackaged())
            return Map((await StartupTask.GetAsync(TaskId)).State);

        return await Task.Run(ReadRunValue);
    }

    /// <inheritdoc />
    public async Task<SelfStartupState> SetAsync(bool enabled)
    {
        if (IsPackaged())
        {
            var task = await StartupTask.GetAsync(TaskId);
            if (enabled)
                return Map(await task.RequestEnableAsync());

            task.Disable();
            return Map(task.State);
        }

        return await Task.Run(() => WriteRunValue(enabled));
    }

    private static SelfStartupState ReadRunValue()
    {
        using var key = Registry.CurrentUser.OpenSubKey(RunKey);
        return key?.GetValue(RunValue) is string ? SelfStartupState.Enabled : SelfStartupState.Disabled;
    }

    private static SelfStartupState WriteRunValue(bool enabled)
    {
        try
        {
            using var key = Registry.CurrentUser.CreateSubKey(RunKey, writable: true);
            if (enabled && Environment.ProcessPath is { } exe)
                key.SetValue(RunValue, $"\"{exe}\"");
            else
                key.DeleteValue(RunValue, throwOnMissingValue: false);
        }
        catch (Exception ex) when (ex is UnauthorizedAccessException or System.Security.SecurityException or IOException)
        {
            Debug.WriteLine($"Could not change starting with Windows: {ex.Message}");
        }

        return ReadRunValue();
    }

    private static SelfStartupState Map(StartupTaskState state) => state switch
    {
        StartupTaskState.Enabled or StartupTaskState.EnabledByPolicy => SelfStartupState.Enabled,
        StartupTaskState.Disabled => SelfStartupState.Disabled,
        StartupTaskState.DisabledByUser or StartupTaskState.DisabledByPolicy => SelfStartupState.DisabledByUser,
        _ => SelfStartupState.Unavailable,
    };

    /// <summary>The Store build runs with package identity; the zip build does not.</summary>
    internal static bool IsPackaged()
    {
        try
        {
            return Package.Current is not null;
        }
        catch (Exception ex) when (ex is InvalidOperationException or System.Runtime.InteropServices.COMException)
        {
            return false;
        }
    }
}
