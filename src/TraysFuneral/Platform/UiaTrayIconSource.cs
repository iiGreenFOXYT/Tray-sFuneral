using System.Diagnostics;
using System.Runtime.InteropServices;
using Interop.UIAutomationClient;
using TraysFuneral.Core.Abstractions;
using TraysFuneral.Core.Models;

namespace TraysFuneral.Platform;

/// <summary>
/// Reads the notification area through UI Automation, on a background thread.
/// </summary>
public sealed class UiaTrayIconSource : ITrayIconSource
{
    private const int NamePropertyId = 30005;   // UIA_NamePropertyId
    private const int InvokePatternId = 10000;  // UIA_InvokePatternId
    private static readonly TimeSpan OverflowOpenDelay = TimeSpan.FromMilliseconds(300);

    /// <inheritdoc />
    public Task<IReadOnlyList<TrayIcon>> ScanAsync(CancellationToken cancellationToken)
        => Task.Run(() => ScanCoreAsync(cancellationToken), cancellationToken);

    private static async Task<IReadOnlyList<TrayIcon>> ScanCoreAsync(CancellationToken cancellationToken)
    {
        var automation = new CUIAutomation();
        try
        {
            var root = automation.GetRootElement();
            var icons = new List<TrayIcon>();
            ReadArea(automation, root, "User Promoted Notification Area", icons);
            ReadArea(automation, root, "System Promoted Notification Area", icons);

            // Hidden icons only exist in the tree while the overflow flyout is open.
            var chevron = FindByName(automation, root, "Notification Chevron");
            if (chevron?.GetCurrentPattern(InvokePatternId) is IUIAutomationInvokePattern invoke)
            {
                invoke.Invoke();
                await Task.Delay(OverflowOpenDelay, cancellationToken).ConfigureAwait(false);
                ReadArea(automation, root, "Overflow Notification Area", icons);
            }

            return icons;
        }
        catch (COMException ex)
        {
            Debug.WriteLine($"UI Automation failed: {ex.Message}");
            return [];
        }
        finally
        {
            Marshal.FinalReleaseComObject(automation);
        }
    }

    private static void ReadArea(IUIAutomation automation, IUIAutomationElement root, string areaName, List<TrayIcon> icons)
    {
        var area = FindByName(automation, root, areaName);
        if (area is null)
            return;

        var children = area.FindAll(TreeScope.TreeScope_Children, automation.CreateTrueCondition());
        for (var i = 0; i < children.Length; i++)
        {
            var child = children.GetElement(i);
            icons.Add(new TrayIcon(GetOwnerPid(child), child.CurrentName));
        }
    }

    private static IUIAutomationElement? FindByName(IUIAutomation automation, IUIAutomationElement root, string name)
        => root.FindFirst(TreeScope.TreeScope_Subtree, automation.CreatePropertyCondition(NamePropertyId, name));

    private static int GetOwnerPid(IUIAutomationElement element)
    {
        var hWnd = (nint)element.CurrentNativeWindowHandle;
        if (hWnd == 0)
            return 0;

        _ = NativeMethods.GetWindowThreadProcessId(hWnd, out var pid);
        return (int)pid;
    }
}
