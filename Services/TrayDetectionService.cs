using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows.Automation;
using TraysFuneral.Helpers;
using TraysFuneral.Models;

namespace TraysFuneral.Services;

public class TrayDetectionService
{
    public List<TrayApp> ScanTrayIcons()
    {
        var seenPids = new HashSet<int>();
        var results = new List<TrayApp>();

        try
        {
            EnumerateNotificationArea("User Promoted Notification Area", seenPids, results);
            EnumerateNotificationArea("System Promoted Notification Area", seenPids, results);
        }
        catch
        {
        }

        try
        {
            var chevron = AutomationElement.RootElement.FindFirst(
                TreeScope.Subtree,
                new PropertyCondition(AutomationElement.NameProperty, "Notification Chevron"));

            if (chevron is not null)
            {
                var invokePattern = chevron.GetCurrentPattern(InvokePattern.Pattern) as InvokePattern;
                invokePattern?.Invoke();

                Thread.Sleep(300);

                EnumerateNotificationArea("Overflow Notification Area", seenPids, results);
            }
        }
        catch
        {
        }

        return results;
    }

    private static void EnumerateNotificationArea(string name, HashSet<int> seenPids, List<TrayApp> results)
    {
        var area = AutomationElement.RootElement.FindFirst(
            TreeScope.Subtree,
            new PropertyCondition(AutomationElement.NameProperty, name));

        if (area is null) return;

        var children = area.FindAll(TreeScope.Children, Condition.TrueCondition);

        for (var i = 0; i < children.Count; i++)
        {
            var child = children[i];
            var pid = GetPidFromAutomationElement(child);

            if (pid <= 0 || !seenPids.Add(pid)) continue;

            try
            {
                var process = Process.GetProcessById(pid);
                var name = GetAppName(process, child);
                var exePath = GetExePath(process);

                if (!ExclusionList.ShouldExclude(name) && !ExclusionList.ShouldExclude(process.ProcessName))
                {
                    results.Add(new TrayApp
                    {
                        Pid = pid,
                        Name = name,
                        ExePath = exePath,
                        Tooltip = child.Current.Name,
                        IsRunning = true,
                        IsSelected = false
                    });
                }
            }
            catch
            {
            }
        }
    }

    private static int GetPidFromAutomationElement(AutomationElement element)
    {
        try
        {
            var nativeWindowHandle = element.Current.NativeWindowHandle;
            if (nativeWindowHandle == 0) return 0;

            var hWnd = new IntPtr(nativeWindowHandle);
            GetWindowThreadProcessId(hWnd, out var pid);
            return (int)pid;
        }
        catch
        {
            return 0;
        }
    }

    private static string GetAppName(Process process, AutomationElement element)
    {
        var tooltip = element.Current.Name;
        if (!string.IsNullOrWhiteSpace(tooltip) && tooltip.Length < 100)
            return tooltip;

        try
        {
            var name = process.MainModule?.FileVersionInfo?.FileDescription;
            if (!string.IsNullOrWhiteSpace(name))
                return name;
        }
        catch
        {
        }

        return process.ProcessName;
    }

    private static string GetExePath(Process process)
    {
        try
        {
            return process.MainModule?.FileName ?? string.Empty;
        }
        catch
        {
            return string.Empty;
        }
    }

    [DllImport("user32.dll")]
    private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint lpdwProcessId);
}
