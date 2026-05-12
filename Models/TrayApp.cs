using CommunityToolkit.Mvvm.ComponentModel;

namespace TraysFuneral.Models;

public partial class TrayApp : ObservableObject
{
    public int Pid { get; init; }
    public required string Name { get; init; }
    public required string ExePath { get; init; }
    public string? Tooltip { get; init; }

    [ObservableProperty]
    private bool _isSelected;

    [ObservableProperty]
    private bool _isRunning;

    public bool IsKillable => IsRunning;
    public bool IsStartable => !IsRunning && !string.IsNullOrEmpty(ExePath);
}
