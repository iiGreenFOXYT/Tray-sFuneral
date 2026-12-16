using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

namespace TraysFuneral.Platform;

/// <summary>
/// Win32 calls that .NET does not wrap.
/// </summary>
internal static class NativeMethods
{
    private const uint ProcessQueryLimitedInformation = 0x1000;
    private const int MaxPath = 32767;

    [DllImport("user32.dll", SetLastError = true)]
    internal static extern uint GetWindowThreadProcessId(nint hWnd, out uint lpdwProcessId);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern SafeProcessHandle OpenProcess(uint dwDesiredAccess, bool bInheritHandle, int dwProcessId);

    [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    private static extern bool QueryFullProcessImageNameW(SafeProcessHandle hProcess, uint dwFlags, [Out] char[] lpExeName, ref int lpdwSize);

    /// <summary>
    /// Full path of a process's program, or null when Windows will not tell us.
    /// Uses the limited query right, which works across architectures and for most elevated processes.
    /// </summary>
    internal static string? GetProcessPath(int pid)
    {
        using var handle = OpenProcess(ProcessQueryLimitedInformation, false, pid);
        if (handle.IsInvalid)
            return null;

        var buffer = new char[MaxPath];
        var size = buffer.Length;
        return QueryFullProcessImageNameW(handle, 0, buffer, ref size) ? new string(buffer, 0, size) : null;
    }
}
