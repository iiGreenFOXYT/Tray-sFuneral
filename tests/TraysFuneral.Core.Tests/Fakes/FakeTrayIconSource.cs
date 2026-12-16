using TraysFuneral.Core.Abstractions;
using TraysFuneral.Core.Models;

namespace TraysFuneral.Core.Tests.Fakes;

/// <summary>A notification area with a fixed set of icons.</summary>
internal sealed class FakeTrayIconSource : ITrayIconSource
{
    public List<TrayIcon> Icons { get; } = [];

    /// <summary>When set, scanning throws it.</summary>
    public Exception? Failure { get; set; }

    public Task<IReadOnlyList<TrayIcon>> ScanAsync(CancellationToken cancellationToken)
        => Failure is null
            ? Task.FromResult<IReadOnlyList<TrayIcon>>([.. Icons])
            : Task.FromException<IReadOnlyList<TrayIcon>>(Failure);
}
