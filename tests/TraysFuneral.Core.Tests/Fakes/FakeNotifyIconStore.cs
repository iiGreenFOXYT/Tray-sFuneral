using TraysFuneral.Core.Abstractions;
using TraysFuneral.Core.Models;

namespace TraysFuneral.Core.Tests.Fakes;

/// <summary>In-memory NotifyIconSettings records and EnableAutoTray.</summary>
internal sealed class FakeNotifyIconStore : INotifyIconStore
{
    public bool HasPerIconSettings { get; set; } = true;

    public List<NotifyIconRecord> Records { get; } = [];

    public int? AutoTray { get; set; }

    public bool AutoTrayWritten { get; private set; }

    /// <summary>When true, every write throws <see cref="UnauthorizedAccessException"/>.</summary>
    public bool WritesDenied { get; set; }

    public event EventHandler? Changed;

    public NotifyIconRecord Add(string id, string path, string tooltip, uint uid = 1, int? promoted = null)
    {
        var record = new NotifyIconRecord(id, path, tooltip, uid, null, promoted);
        Records.Add(record);
        return record;
    }

    public int? Promoted(string id) => Records.Single(r => r.Id == id).IsPromoted;

    public void RaiseChanged() => Changed?.Invoke(this, EventArgs.Empty);

    public IReadOnlyList<NotifyIconRecord> ReadIcons() => HasPerIconSettings ? [.. Records] : [];

    public void WritePromoted(string id, int? value)
    {
        if (WritesDenied)
            throw new UnauthorizedAccessException();

        var at = Records.FindIndex(r => r.Id == id);
        if (at >= 0)
            Records[at] = Records[at] with { IsPromoted = value };
    }

    public int? ReadAutoTray() => AutoTray;

    public void WriteAutoTray(int? value)
    {
        if (WritesDenied)
            throw new UnauthorizedAccessException();

        AutoTray = value;
        AutoTrayWritten = true;
    }
}
