using System.Diagnostics;
using System.Runtime.InteropServices;
using Interop.UIAutomationClient;
using TraysFuneral.Core.Abstractions;
using TraysFuneral.Core.Models;

namespace TraysFuneral.Platform;

/// <summary>
/// Reads and clicks the notification area through UI Automation, on a background thread.
/// <list type="bullet">
/// <item>Windows 11: app icons are buttons with the automation ID <c>NotifyItemIcon</c>, named by their tooltip; the
/// taskbar's own buttons (hidden icons, network, volume, clock) use <c>SystemTrayIcon</c>. Hidden icons live in the
/// <c>TopLevelWindowForOverflowXamlIsland</c> flyout and only exist while it is open.</item>
/// <item>Windows 10: the toolbars named "User Promoted Notification Area" and "Overflow Notification Area".</item>
/// </list>
/// Scanning never opens the hidden icons flyout, so it never takes focus from the hub. Clicking moves the pointer and
/// clicks, as a person would; nothing is injected into Explorer. See docs/research/tray-replacement-2026-12.md.
/// </summary>
public sealed class UiaTrayIconSource : ITrayIconSource, ITrayIconInvoker
{
    internal const string AppIconId = "NotifyItemIcon";
    internal const string SystemIconId = "SystemTrayIcon";
    internal const string OverflowWindowClass = "TopLevelWindowForOverflowXamlIsland";
    internal const string ChevronClass = "SystemTray.NormalButton";

    private const int NamePropertyId = 30005;           // UIA_NamePropertyId
    private const int AutomationIdPropertyId = 30011;   // UIA_AutomationIdPropertyId
    private const int InvokePatternId = 10000;          // UIA_InvokePatternId
    private const int Windows11Build = 22000;

    /// <summary>Names the hidden icons button has, for builds where its class does not say so.</summary>
    private static readonly string[] ChevronNames =
        ["Show Hidden Icons", "Show hidden icons", "Notification Chevron", "إظهار الأيقونات المخفية"];

    /// <summary>Time for the flyout to close before a click, so the click reaches the taskbar.</summary>
    private static readonly TimeSpan DismissDelay = TimeSpan.FromMilliseconds(200);

    /// <summary>How often, and how many times, to look for an icon after opening the hidden icons flyout.</summary>
    private static readonly TimeSpan OverflowPoll = TimeSpan.FromMilliseconds(80);
    private const int OverflowPolls = 12;

    private readonly WindowsTrayShell _shell;

    /// <summary>Creates the source; <paramref name="shell"/> answers where an icon is.</summary>
    public UiaTrayIconSource(WindowsTrayShell shell) => _shell = shell;

    private static bool IsWindows11 => Environment.OSVersion.Version.Build >= Windows11Build;

    /// <inheritdoc />
    public Task<IReadOnlyList<TrayIcon>> ScanAsync(CancellationToken cancellationToken)
        => Task.Run<IReadOnlyList<TrayIcon>>(
            () => WithAutomation(automation =>
            {
                var taskbar = Taskbar(automation);
                if (taskbar is null)
                    return [];

                if (IsWindows11)
                    return AppButtons(automation, taskbar).Select(e => new TrayIcon(0, e.CurrentName, Bounds: Bounds(e))).ToList();

                var explorer = NativeMethods.OwnerPid(NativeMethods.FindWindow("Shell_TrayWnd", null));
                var icons = new List<TrayIcon>();
                ReadWindows10Area(automation, taskbar, "User Promoted Notification Area", explorer, false, icons);
                ReadWindows10Area(automation, taskbar, "System Promoted Notification Area", explorer, false, icons);
                var overflow = NativeMethods.FindWindow("NotifyIconOverflowWindow", null);
                if (overflow != 0)
                    ReadWindows10Area(automation, automation.ElementFromHandle(overflow), "Overflow Notification Area", explorer, true, icons);
                return icons;
            }, []),
            cancellationToken);

    /// <inheritdoc />
    public async Task<bool> ClickAsync(TrayIconRef? icon, string? name, TrayClick click, CancellationToken cancellationToken)
    {
        await Task.Delay(DismissDelay, cancellationToken).ConfigureAwait(false);
        return await Task.Run(() => Click(icon, name, click, cancellationToken), cancellationToken).ConfigureAwait(false);
    }

    /// <summary>Finds the hidden icons button, or null when the taskbar has none (the setting is off, or no icon is hidden).</summary>
    internal static IUIAutomationElement? FindChevron(CUIAutomation automation)
    {
        var taskbar = Taskbar(automation);
        if (taskbar is null)
            return null;

        // Windows 11 24H2 (build 26100, read by --tray-report in CI): the hidden icons button is the first taskbar button
        // with the automation ID SystemTrayIcon and the class SystemTray.NormalButton; network, volume, clock and the
        // rest use other classes (AccentButton, OmniButtonLeft, OmniButtonRight, ShowDesktopButton).
        var system = taskbar.FindAll(TreeScope.TreeScope_Descendants, automation.CreatePropertyCondition(AutomationIdPropertyId, SystemIconId));
        IUIAutomationElement? normal = null;
        for (var i = 0; i < system.Length; i++)
        {
            var element = system.GetElement(i);
            var className = element.CurrentClassName ?? "";
            if (className.Contains("Chevron", StringComparison.OrdinalIgnoreCase) || ChevronNames.Contains(element.CurrentName))
                return element;
            if (normal is null && className == ChevronClass)
                normal = element;
        }

        if (normal is not null)
            return normal;

        foreach (var chevronName in ChevronNames)
        {
            var byName = taskbar.FindFirst(TreeScope.TreeScope_Descendants, automation.CreatePropertyCondition(NamePropertyId, chevronName));
            if (byName is not null)
                return byName;
        }

        return null;
    }

    /// <summary>Invokes an element (a button press). Returns false when it has no invoke pattern.</summary>
    internal static bool Invoke(IUIAutomationElement element)
    {
        if (element.GetCurrentPattern(InvokePatternId) is not IUIAutomationInvokePattern invoke)
            return false;

        invoke.Invoke();
        return true;
    }

    private bool Click(TrayIconRef? icon, string? name, TrayClick click, CancellationToken cancellationToken)
        => WithAutomation(
            automation =>
            {
                var right = click == TrayClick.Secondary;
                var chevron = FindChevron(automation);

                // By reference first: Windows says where the icon is, so no name has to match.
                if (icon is not null && _shell.Locate(icon) is { } rect)
                {
                    if (OnTaskbar(rect) && !Covers(chevron, rect))
                        return NativeMethods.ClickAt(rect.CenterX, rect.CenterY, right);

                    if (chevron is not null && OpenOverflow(chevron))
                    {
                        for (var i = 0; i < OverflowPolls && !cancellationToken.IsCancellationRequested; i++)
                        {
                            Thread.Sleep(OverflowPoll);
                            if (_shell.Locate(icon) is { } shown && InOverflow(shown))
                                return NativeMethods.ClickAt(shown.CenterX, shown.CenterY, right);
                        }
                    }
                }

                // By name: the icon on the taskbar, or in the hidden icons flyout.
                if (string.IsNullOrWhiteSpace(name))
                    return false;

                var element = FindByName(automation, Taskbar(automation), name);
                if (element is null && chevron is not null && OpenOverflow(chevron))
                {
                    for (var i = 0; i < OverflowPolls && element is null && !cancellationToken.IsCancellationRequested; i++)
                    {
                        Thread.Sleep(OverflowPoll);
                        var overflow = NativeMethods.FindWindow(OverflowWindowClass, null);
                        element = overflow == 0 ? null : FindByName(automation, automation.ElementFromHandle(overflow), name);
                    }
                }

                if (element is null)
                    return false;

                if (!right && Invoke(element))
                    return true;

                var bounds = Bounds(element);
                return bounds is { IsEmpty: false } b && NativeMethods.ClickAt(b.CenterX, b.CenterY, right);
            },
            false);

    private static IUIAutomationElement? Taskbar(CUIAutomation automation)
    {
        var hWnd = NativeMethods.FindWindow("Shell_TrayWnd", null);
        return hWnd == 0 ? null : automation.ElementFromHandle(hWnd);
    }

    private static List<IUIAutomationElement> AppButtons(CUIAutomation automation, IUIAutomationElement root)
    {
        var found = root.FindAll(TreeScope.TreeScope_Descendants, automation.CreatePropertyCondition(AutomationIdPropertyId, AppIconId));
        var buttons = new List<IUIAutomationElement>(found.Length);
        for (var i = 0; i < found.Length; i++)
            buttons.Add(found.GetElement(i));
        return buttons;
    }

    private static IUIAutomationElement? FindByName(CUIAutomation automation, IUIAutomationElement? root, string name)
    {
        if (root is null)
            return null;

        if (IsWindows11)
            return AppButtons(automation, root).FirstOrDefault(e => string.Equals(e.CurrentName, name, StringComparison.Ordinal));

        return root.FindFirst(TreeScope.TreeScope_Descendants, automation.CreatePropertyCondition(NamePropertyId, name));
    }

    private static void ReadWindows10Area(CUIAutomation automation, IUIAutomationElement root, string areaName, int explorerPid, bool hidden, List<TrayIcon> icons)
    {
        var area = root.FindFirst(TreeScope.TreeScope_Subtree, automation.CreatePropertyCondition(NamePropertyId, areaName));
        if (area is null)
            return;

        var children = area.FindAll(TreeScope.TreeScope_Children, automation.CreateTrueCondition());
        for (var i = 0; i < children.Length; i++)
        {
            var child = children.GetElement(i);
            var hWnd = (nint)child.CurrentNativeWindowHandle;
            var pid = hWnd == 0 ? 0 : NativeMethods.OwnerPid(hWnd);

            // A toolbar button reports the toolbar's window, which Explorer owns: that says nothing about the app.
            icons.Add(new TrayIcon(pid == explorerPid ? 0 : pid, child.CurrentName, IsHidden: hidden, Bounds: Bounds(child)));
        }
    }

    private static bool OpenOverflow(IUIAutomationElement chevron)
    {
        var overflow = NativeMethods.FindWindow(OverflowWindowClass, null);
        if (overflow != 0 && NativeMethods.IsWindowVisible(overflow))
            return true;

        try
        {
            return Invoke(chevron);
        }
        catch (COMException ex)
        {
            Debug.WriteLine($"Could not open the hidden icons: {ex.Message}");
            return false;
        }
    }

    private static bool OnTaskbar(ScreenRect rect)
    {
        var taskbar = NativeMethods.FindWindow("Shell_TrayWnd", null);
        return !rect.IsEmpty && taskbar != 0 && NativeMethods.GetWindowRect(taskbar, out var r)
               && new ScreenRect(r.Left, r.Top, r.Right, r.Bottom).Contains(rect.CenterX, rect.CenterY);
    }

    private static bool InOverflow(ScreenRect rect)
    {
        var overflow = NativeMethods.FindWindow(OverflowWindowClass, null);
        if (overflow == 0)
            overflow = NativeMethods.FindWindow("NotifyIconOverflowWindow", null);
        return !rect.IsEmpty && overflow != 0 && NativeMethods.IsWindowVisible(overflow) && NativeMethods.GetWindowRect(overflow, out var r)
               && new ScreenRect(r.Left, r.Top, r.Right, r.Bottom).Contains(rect.CenterX, rect.CenterY);
    }

    /// <summary>A hidden icon's rectangle can be the hidden icons button's; clicking there would open the flyout instead.</summary>
    private static bool Covers(IUIAutomationElement? chevron, ScreenRect rect)
        => chevron is not null && Bounds(chevron) is { IsEmpty: false } b && b.Contains(rect.CenterX, rect.CenterY);

    private static ScreenRect? Bounds(IUIAutomationElement element)
    {
        var r = element.CurrentBoundingRectangle;
        return new ScreenRect(r.left, r.top, r.right, r.bottom);
    }

    private static T WithAutomation<T>(Func<CUIAutomation, T> work, T onFailure)
    {
        var automation = new CUIAutomation();
        try
        {
            return work(automation);
        }
        catch (COMException ex)
        {
            Debug.WriteLine($"UI Automation failed: {ex.Message}");
            return onFailure;
        }
        finally
        {
            Marshal.FinalReleaseComObject(automation);
        }
    }
}
