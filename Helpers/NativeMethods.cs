using System.Runtime.InteropServices;

namespace TraysFuneral.Helpers;

public static class NativeMethods
{
    [DllImport("user32.dll", SetLastError = true)]
    public static extern bool GetCursorPos(out POINT lpPoint);

    [DllImport("user32.dll", SetLastError = true)]
    public static extern IntPtr MonitorFromPoint(POINT pt, uint dwFlags);

    [DllImport("user32.dll", SetLastError = true)]
    public static extern bool GetMonitorInfoW(IntPtr hMonitor, ref MONITORINFO lpmi);

    [StructLayout(LayoutKind.Sequential)]
    public struct POINT
    {
        public int X;
        public int Y;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    public struct MONITORINFO
    {
        public int cbSize;
        public RECT rcMonitor;
        public RECT rcWork;
        public uint dwFlags;

        public static MONITORINFO Default => new() { cbSize = Marshal.SizeOf<MONITORINFO>() };
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct RECT
    {
        public int Left;
        public int Top;
        public int Right;
        public int Bottom;
    }

    public const uint MONITOR_DEFAULTTONEAREST = 2;

    public static (int x, int y) GetTaskbarPosition()
    {
        GetCursorPos(out var cursor);
        var hMonitor = MonitorFromPoint(cursor, MONITOR_DEFAULTTONEAREST);

        var info = MONITORINFO.Default;
        if (!GetMonitorInfoW(hMonitor, ref info)) return (0, 0);

        var work = info.rcWork;
        var mon = info.rcMonitor;

        if (work.Bottom < mon.Bottom)
            return (work.Right, work.Bottom);

        if (work.Right < mon.Right)
            return (work.Right, work.Bottom);

        return (work.Right, work.Bottom);
    }
}
