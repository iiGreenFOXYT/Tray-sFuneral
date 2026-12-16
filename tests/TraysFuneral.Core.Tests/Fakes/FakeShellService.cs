using TraysFuneral.Core.Abstractions;

namespace TraysFuneral.Core.Tests.Fakes;

/// <summary>Records which files File Explorer was asked to show.</summary>
internal sealed class FakeShellService : IShellService
{
    public List<string> Shown { get; } = [];

    /// <summary>When false, every request fails as if the file were missing.</summary>
    public bool Succeeds { get; set; } = true;

    public bool ShowInFolder(string filePath)
    {
        Shown.Add(filePath);
        return Succeeds;
    }
}
