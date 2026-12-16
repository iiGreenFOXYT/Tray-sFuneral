using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows.Automation;
using TraysFuneral.Helpers;
using TraysFuneral.Models;

namespace TraysFuneral.Services;

/// <summary>
/// Service for detecting and scanning system tray icons.
/// Uses Windows Automation UI to enumerate notification areas.
/// </summary>
public class TrayDetectionService
{
    private const int OverflowAnimationDelayMs = 300;

    /// <summary>
    /// Scans the system tray and returns all detected applications.
    /// Includes both visible and overflow tray icons.
    /// </summary>
    /// <returns>List of TrayApp objects found in the notification area</returns>
    public List<TrayApp> ScanTrayIcons()
    {
        var seenPids = new HashSet<int>();
        var results = new List<TrayApp>();

        try
        {
            EnumerateNotificationArea("User Promoted Notification Area", seenPids, results);
            EnumerateNotificationArea("System Promoted Notification Area", seenPids, results);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error enumerating standard notification area: {ex.Message}");
        }

        // Expand overflow tray to see hidden icons
        try
        {
            var chevron = AutomationElement.RootElement.FindFirst(
                TreeScope.Subtree,
                new PropertyCondition(AutomationElement.NameProperty, "Notification Chevron"));

            if (chevron is not null)
            {
                var invokePattern = chevron.GetCurrentPattern(InvokePattern.Pattern) as InvokePattern;
                invokePattern?.Invoke();

                System.Threading.Thread.Sleep(OverflowAnimationDelayMs);

                try
                {
                    EnumerateNotificationArea("Overflow Notification Area", seenPids, results);
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"Error enumerating overflow notification area: {ex.Message}");
                }
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error accessing overflow tray: {ex.Message}");
        }

        return results;
    }

    private static void EnumerateNotificationArea(string areaName, HashSet<int> seenPids, List<TrayApp> results)
    {
        var area = AutomationElement.RootElement.FindFirst(
            TreeScope.Subtree,
            new PropertyCondition(AutomationElement.NameProperty, areaName));

        if (area is null) return;

        try
        {
            var children = area.FindAll(TreeScope.Children, Condition.TrueCondition);

            for (var i = 0; i < children.Count; i++)
            {
                var child = children[i];
                var pid = GetPidFromAutomationElement(child);

                if (pid <= 0 || !seenPids.Add(pid)) continue;

                try
                {
                    using var process = Process.GetProcessById(pid);

                    // Windows components (explorer.exe owns most tray buttons), services, other users'
                    // processes and this app are never listed, so they can never be ended.
                    if (!ProcessSafety.CanTouch(process, out var exePath) || exePath is null)
                        continue;

                    var name = GetAppName(exePath, process, child);
                    if (ExclusionList.ShouldHide(name) || ExclusionList.ShouldHide(process.ProcessName))
                        continue;

                    results.Add(new TrayApp
                    {
                        Pid = pid,
                        StartTime = ProcessControlService.TryGetStartTime(process),
                        ProcessName = process.ProcessName,
                        Name = name,
                        ExePath = exePath,
                        Tooltip = child.Current.Name,
                        IsRunning = true,
                        IsSelected = false
                    });
                }
                catch (ArgumentException)
                {
                    // Process no longer exists
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"Error processing tray app with PID {pid}: {ex.Message}");
                }
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error enumerating {areaName}: {ex.Message}");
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
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error getting PID from automation element: {ex.Message}");
            return 0;
        }
    }

    private static string GetAppName(string exePath, Process process, AutomationElement element)
    {
        var tooltip = element.Current.Name;
        if (!string.IsNullOrWhiteSpace(tooltip) && tooltip.Length < 100)
            return tooltip;

        try
        {
            var name = FileVersionInfo.GetVersionInfo(exePath).FileDescription;
            if (!string.IsNullOrWhiteSpace(name))
                return name;
        }
        catch (FileNotFoundException ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error getting file description: {ex.Message}");
        }

        return process.ProcessName;
    }

    [DllImport("user32.dll")]
    private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint lpdwProcessId);
}
