using CommunityToolkit.Mvvm.ComponentModel;

namespace TraysFuneral.Models;

public partial class StartupEntry : ObservableObject
{
    public required string Name { get; init; }
    public required string ExePath { get; init; }
    public required string Source { get; init; }
    public string? Arguments { get; init; }

    [ObservableProperty]
    private bool _isEnabled;

    [ObservableProperty]
    private bool _isSelected;
}
