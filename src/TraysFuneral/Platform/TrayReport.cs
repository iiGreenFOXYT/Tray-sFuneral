using System.Runtime.InteropServices;
using System.Text;
using Interop.UIAutomationClient;
using Microsoft.Win32;

namespace TraysFuneral.Platform;

/// <summary>
/// Writes what the app can see of the notification area to a text file: the UI Automation elements under the taskbar
/// and the hidden icons flyout, and the per-icon settings Windows keeps in the registry. For bug reports ("an app is
/// missing") and for CI. Reads only; it opens the hidden icons flyout once and changes nothing.
/// Run as <c>TraysFuneral.exe --tray-report &lt;file&gt;</c>.
/// </summary>
internal static class TrayReport
{
    private const int MaxDepth = 14;
    private const int IsInvokePatternAvailablePropertyId = 30031;

    /// <summary>Writes the report to <paramref name="path"/>. Never throws; failures go into the report.</summary>
    public static void Write(string path, string? appsSection)
    {
        var text = new StringBuilder();
        text.AppendLine($"Tray's Funeral tray report, {DateTime.UtcNow:u}");
        text.AppendLine($"Windows {Environment.OSVersion.Version}, {RuntimeInformation.OSArchitecture}");
        text.AppendLine();

        try
        {
            var automation = UiaTrayIconSource.Create();
            try
            {
                DumpWindow(automation, "Shell_TrayWnd", text);
                DumpWindow(automation, "TopLevelWindowForOverflowXamlIsland", text);
                text.AppendLine(OpenHiddenIcons(automation));
                DumpWindow(automation, "TopLevelWindowForOverflowXamlIsland", text);
                DumpWindow(automation, "NotifyIconOverflowWindow", text);
            }
            finally
            {
                Marshal.FinalReleaseComObject(automation);
            }
        }
        catch (Exception ex)
        {
            text.AppendLine($"UI Automation failed: {ex}");
        }

        DumpRegistry(text, path);

        if (appsSection is not null)
        {
            text.AppendLine();
            text.AppendLine("== What the app lists");
            text.AppendLine(appsSection);
        }

        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path)) ?? ".");
        File.WriteAllText(path, text.ToString());
    }

    /// <summary>Opens the hidden icons flyout the way <see cref="UiaTrayIconSource"/> does, so its icons are in the tree.</summary>
    private static string OpenHiddenIcons(IUIAutomation automation)
    {
        try
        {
            var chevron = UiaTrayIconSource.FindChevron(automation);
            if (chevron is null)
                return "== Hidden icons button: not found";

            var described = Describe(chevron);
            var opened = UiaTrayIconSource.Invoke(chevron);
            Thread.Sleep(800);
            return $"== Hidden icons button: {described}, invoked: {opened}";
        }
        catch (COMException ex)
        {
            return $"== Hidden icons button failed: {ex.Message}";
        }
    }

    private static void DumpWindow(IUIAutomation automation, string className, StringBuilder text)
    {
        var hWnd = NativeMethods.FindWindow(className, null);
        text.AppendLine($"== Window {className}: {(hWnd == 0 ? "not found" : $"0x{hWnd:X}")}");
        if (hWnd == 0)
            return;

        try
        {
            var root = automation.ElementFromHandle(hWnd);
            Dump(automation.RawViewWalker, root, text, 0);
        }
        catch (COMException ex)
        {
            text.AppendLine($"  failed: {ex.Message}");
        }

        text.AppendLine();
    }

    private static void Dump(IUIAutomationTreeWalker walker, IUIAutomationElement element, StringBuilder text, int depth)
    {
        if (depth > MaxDepth)
            return;

        text.Append(' ', depth * 2).AppendLine(Describe(element));

        var child = walker.GetFirstChildElement(element);
        while (child is not null)
        {
            Dump(walker, child, text, depth + 1);
            child = walker.GetNextSiblingElement(child);
        }
    }

    private static string Describe(IUIAutomationElement e)
    {
        try
        {
            var rect = e.CurrentBoundingRectangle;
            var invoke = e.GetCurrentPropertyValue(IsInvokePatternAvailablePropertyId) is true ? " invoke" : "";
            var hWnd = (nint)e.CurrentNativeWindowHandle;
            var owner = "";
            if (hWnd != 0)
            {
                _ = NativeMethods.GetWindowThreadProcessId(hWnd, out var pid);
                owner = $" hwnd=0x{hWnd:X} pid={pid}";
            }

            return $"[{e.CurrentControlType}] name=\"{e.CurrentName}\" id=\"{e.CurrentAutomationId}\" class=\"{e.CurrentClassName}\" " +
                   $"framework=\"{e.CurrentFrameworkId}\" rect={rect.left},{rect.top},{rect.right},{rect.bottom}{owner}{invoke}";
        }
        catch (COMException ex)
        {
            return $"(element gone: {ex.Message})";
        }
    }

    /// <summary>
    /// Lists every icon Windows keeps settings for. Our own icon's IconSnapshot (the picture the taskbar last drew for it)
    /// is saved beside the report as tray-icon-snapshot.png, so CI shows what the taskbar actually painted.
    /// </summary>
    private static void DumpRegistry(StringBuilder text, string reportPath)
    {
        text.AppendLine(@"== HKCU\Control Panel\NotifyIconSettings");
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(@"Control Panel\NotifyIconSettings");
            if (key is null)
            {
                text.AppendLine("  not present");
            }
            else
            {
                foreach (var name in key.GetSubKeyNames())
                {
                    using var icon = key.OpenSubKey(name);
                    if (icon is null)
                        continue;

                    var values = icon.GetValueNames()
                        .Select(v => icon.GetValue(v) is byte[] bytes ? $"{v}=<{bytes.Length} bytes>" : $"{v}={icon.GetValue(v)}");
                    text.AppendLine($"  {name}: {string.Join("; ", values)}");

                    if (icon.GetValue("ExecutablePath") is string exe
                        && exe.Contains("TraysFuneral", StringComparison.OrdinalIgnoreCase)
                        && icon.GetValue("IconSnapshot") is byte[] { Length: > 0 } snapshot)
                    {
                        var file = Path.Combine(Path.GetDirectoryName(Path.GetFullPath(reportPath)) ?? ".", "tray-icon-snapshot.png");
                        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
                        File.WriteAllBytes(file, snapshot);
                        text.AppendLine($"    our IconSnapshot saved to {file}");
                    }
                }
            }

            using var explorer = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Explorer");
            text.AppendLine($"  EnableAutoTray={explorer?.GetValue("EnableAutoTray") ?? "(not set)"}");
        }
        catch (Exception ex) when (ex is UnauthorizedAccessException or System.Security.SecurityException or IOException)
        {
            text.AppendLine($"  failed: {ex.Message}");
        }
    }
}
