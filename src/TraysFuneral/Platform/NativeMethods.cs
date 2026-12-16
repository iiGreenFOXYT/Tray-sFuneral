using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

namespace TraysFuneral.Platform;

/// <summary>
/// Win32 calls that .NET does not wrap. Every one is documented and works on other processes only through the
/// public APIs: nothing here reads or writes another process's memory or loads code into it.
/// </summary>
internal static class NativeMethods
{
    internal const int WmHotkey = 0x0312;
    internal const uint ModNoRepeat = 0x4000;

    private const uint ProcessQueryLimitedInformation = 0x1000;
    private const int MaxPath = 32767;
    private const nint HwndMessage = -3;
    private const nint HwndBroadcast = 0xFFFF;
    internal const uint WmSettingChange = 0x001A;
    private const uint SmtoAbortIfHung = 0x0002;
    private const uint InputMouse = 0;
    private const uint InputKeyboard = 1;
    private const uint KeyEventKeyUp = 0x0002;

    internal delegate bool EnumWindowsProc(nint hWnd, nint lParam);

    internal delegate nint SubclassProc(nint hWnd, uint msg, nint wParam, nint lParam, nuint id, nuint refData);

    [DllImport("user32.dll", SetLastError = true)]
    internal static extern uint GetWindowThreadProcessId(nint hWnd, out uint lpdwProcessId);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    internal static extern nint FindWindow(string? lpClassName, string? lpWindowName);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern nint FindWindowEx(nint hWndParent, nint hWndChildAfter, string? lpszClass, string? lpszWindow);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool EnumWindows(EnumWindowsProc lpEnumFunc, nint lParam);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static extern bool GetWindowRect(nint hWnd, out Rect lpRect);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static extern bool IsWindowVisible(nint hWnd);

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetCursorPos(int x, int y);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern uint SendInput(uint nInputs, [In] Input[] pInputs, int cbSize);

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static extern bool RegisterHotKey(nint hWnd, int id, uint fsModifiers, uint vk);

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static extern bool UnregisterHotKey(nint hWnd, int id);

    [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern nint SendMessageTimeout(nint hWnd, uint msg, nint wParam, string lParam, uint flags, uint timeout, out nint result);

    [DllImport("comctl32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static extern bool SetWindowSubclass(nint hWnd, SubclassProc pfnSubclass, nuint uIdSubclass, nuint dwRefData);

    [DllImport("comctl32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static extern bool RemoveWindowSubclass(nint hWnd, SubclassProc pfnSubclass, nuint uIdSubclass);

    [DllImport("comctl32.dll")]
    internal static extern nint DefSubclassProc(nint hWnd, uint uMsg, nint wParam, nint lParam);

    [DllImport("shell32.dll")]
    private static extern int Shell_NotifyIconGetRect(ref NotifyIconIdentifier identifier, out Rect iconLocation);

    [DllImport("shell32.dll")]
    private static extern int SHGetKnownFolderPath(ref Guid rfid, uint dwFlags, nint hToken, out nint ppszPath);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static extern bool SetForegroundWindow(nint hWnd);

    [DllImport("user32.dll", EntryPoint = "GetWindowLongPtrW")]
    internal static extern nint GetWindowLongPtr(nint hWnd, int nIndex);

    [DllImport("user32.dll", EntryPoint = "SetWindowLongPtrW")]
    internal static extern nint SetWindowLongPtr(nint hWnd, int nIndex, nint dwNewLong);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static extern bool SetWindowPos(nint hWnd, nint hWndInsertAfter, int x, int y, int cx, int cy, uint uFlags);

    [DllImport("dwmapi.dll")]
    internal static extern int DwmSetWindowAttribute(nint hwnd, uint dwAttribute, ref int pvAttribute, int cbAttribute);

    [DllImport("kernel32.dll")]
    internal static extern uint SetThreadExecutionState(uint esFlags);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern SafeProcessHandle OpenProcess(uint dwDesiredAccess, bool bInheritHandle, int dwProcessId);

    [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    private static extern bool QueryFullProcessImageNameW(SafeProcessHandle hProcess, uint dwFlags, [Out] char[] lpExeName, ref int lpdwSize);

    [DllImport("advapi32.dll", SetLastError = true)]
    internal static extern int RegNotifyChangeKeyValue(SafeRegistryHandle hKey, [MarshalAs(UnmanagedType.Bool)] bool bWatchSubtree, uint dwNotifyFilter, SafeWaitHandle hEvent, [MarshalAs(UnmanagedType.Bool)] bool fAsynchronous);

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

    /// <summary>Every top-level window and every message-only window, with the owning process of each.</summary>
    internal static List<(nint Handle, int Pid)> ListWindows()
    {
        var windows = new List<(nint, int)>();
        EnumWindows(
            (hWnd, _) =>
            {
                windows.Add((hWnd, OwnerPid(hWnd)));
                return true;
            },
            0);

        // Many apps give their tray icon a message-only window, which EnumWindows does not list.
        var next = FindWindowEx(HwndMessage, 0, null, null);
        while (next != 0)
        {
            windows.Add((next, OwnerPid(next)));
            next = FindWindowEx(HwndMessage, next, null, null);
        }

        return windows;
    }

    /// <summary>The process that owns a window, or 0.</summary>
    internal static int OwnerPid(nint hWnd)
    {
        _ = GetWindowThreadProcessId(hWnd, out var pid);
        return (int)pid;
    }

    /// <summary>Where a tray icon is, through Shell_NotifyIconGetRect, or null when Windows has no such icon.</summary>
    internal static Rect? GetNotifyIconRect(nint hWnd, uint uid, Guid? guid)
    {
        var identifier = new NotifyIconIdentifier
        {
            CbSize = (uint)Marshal.SizeOf<NotifyIconIdentifier>(),
            HWnd = guid is null ? hWnd : 0,
            UId = guid is null ? uid : 0,
            GuidItem = guid ?? Guid.Empty,
        };
        return Shell_NotifyIconGetRect(ref identifier, out var rect) == 0 ? rect : null;
    }

    /// <summary>The path of a known folder, or null.</summary>
    internal static string? GetKnownFolderPath(Guid folder)
    {
        if (SHGetKnownFolderPath(ref folder, 0, 0, out var pointer) != 0)
            return null;

        try
        {
            return Marshal.PtrToStringUni(pointer);
        }
        finally
        {
            Marshal.FreeCoTaskMem(pointer);
        }
    }

    /// <summary>Tells Explorer that a notification area setting changed, as the Control Panel page does.</summary>
    internal static void BroadcastTraySettingsChange()
        => SendMessageTimeout(HwndBroadcast, WmSettingChange, 0, "TraySettings", SmtoAbortIfHung, 1000, out _);

    /// <summary>Moves the pointer to a point in physical pixels and clicks there with the left or right button.</summary>
    internal static bool ClickAt(int x, int y, bool right)
    {
        if (!SetCursorPos(x, y))
            return false;

        var (down, up) = right ? (0x0008u, 0x0010u) : (0x0002u, 0x0004u);
        Input[] inputs =
        [
            new() { Type = InputMouse, Data = new InputUnion { Mouse = new MouseInput { Flags = down } } },
            new() { Type = InputMouse, Data = new InputUnion { Mouse = new MouseInput { Flags = up } } },
        ];
        return SendInput((uint)inputs.Length, inputs, Marshal.SizeOf<Input>()) == inputs.Length;
    }

    /// <summary>Presses and releases a key while holding the Windows key, for example Windows+V.</summary>
    internal static bool PressWithWindowsKey(ushort virtualKey)
    {
        const ushort windowsKey = 0x5B;
        Input[] inputs =
        [
            Key(windowsKey, false),
            Key(virtualKey, false),
            Key(virtualKey, true),
            Key(windowsKey, true),
        ];
        return SendInput((uint)inputs.Length, inputs, Marshal.SizeOf<Input>()) == inputs.Length;

        static Input Key(ushort vk, bool up)
            => new() { Type = InputKeyboard, Data = new InputUnion { Keyboard = new KeyboardInput { VirtualKey = vk, Flags = up ? KeyEventKeyUp : 0 } } };
    }

    /// <summary>A screen rectangle in physical pixels.</summary>
    [StructLayout(LayoutKind.Sequential)]
    internal struct Rect
    {
        public int Left;
        public int Top;
        public int Right;
        public int Bottom;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct NotifyIconIdentifier
    {
        public uint CbSize;
        public nint HWnd;
        public uint UId;
        public Guid GuidItem;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct Input
    {
        public uint Type;
        public InputUnion Data;
    }

    [StructLayout(LayoutKind.Explicit)]
    private struct InputUnion
    {
        [FieldOffset(0)]
        public MouseInput Mouse;

        [FieldOffset(0)]
        public KeyboardInput Keyboard;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct MouseInput
    {
        public int Dx;
        public int Dy;
        public uint MouseData;
        public uint Flags;
        public uint Time;
        public nint ExtraInfo;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct KeyboardInput
    {
        public ushort VirtualKey;
        public ushort Scan;
        public uint Flags;
        public uint Time;
        public nint ExtraInfo;
    }
}
