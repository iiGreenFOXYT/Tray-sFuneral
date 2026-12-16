using TraysFuneral.Core.Abstractions;
using TraysFuneral.Core.Services;

namespace TraysFuneral.Core.ViewModels;

/// <summary>What the hub needs beyond the tray apps: pins, the two switches and the Windows tools it opens.</summary>
/// <param name="Settings">Where pins are saved.</param>
/// <param name="ShowAllIcons">The "Show all icons" switch.</param>
/// <param name="KeepAwake">The "Keep awake" switch.</param>
/// <param name="Launcher">Opens the Windows tools.</param>
public sealed record HubServices(SettingsService Settings, ShowAllIconsService ShowAllIcons, KeepAwakeService KeepAwake, ISystemLauncher Launcher);
