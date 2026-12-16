namespace TraysFuneral.Platform;

/// <summary>
/// One copy of the app per Windows session. A second start (the Start menu shortcut, Setup.exe's first run, a double
/// click while it already runs) does not add a second tray icon or fight over the shortcut: it asks the running copy to
/// open its flyout and exits.
/// </summary>
internal sealed class SingleInstance : IDisposable
{
    private const string MutexName = @"Local\TraysFuneral.Instance";
    private const string ShowEventName = @"Local\TraysFuneral.Show";

    private readonly Mutex _mutex;
    private readonly EventWaitHandle _show;
    private RegisteredWaitHandle? _wait;

    private SingleInstance(Mutex mutex, EventWaitHandle show)
    {
        _mutex = mutex;
        _show = show;
    }

    /// <summary>
    /// Claims the session for this process. When another copy already runs, asks it to open its flyout and returns null.
    /// </summary>
    public static SingleInstance? TryClaim()
    {
        var mutex = new Mutex(initiallyOwned: true, MutexName, out var created);
        if (created)
            return new SingleInstance(mutex, new EventWaitHandle(false, EventResetMode.AutoReset, ShowEventName));

        mutex.Dispose();
        try
        {
            if (EventWaitHandle.TryOpenExisting(ShowEventName, out var show))
            {
                using (show)
                    show.Set();
            }
        }
        catch (Exception ex) when (ex is UnauthorizedAccessException or IOException)
        {
            AppLog.Error("Could not reach the copy that already runs", ex);
        }

        return null;
    }

    /// <summary>Runs <paramref name="show"/>, on a thread pool thread, each time another start asks for the flyout.</summary>
    public void OnShowRequested(Action show)
        => _wait = ThreadPool.RegisterWaitForSingleObject(_show, (_, _) => show(), null, Timeout.Infinite, executeOnlyOnce: false);

    /// <inheritdoc />
    public void Dispose()
    {
        _wait?.Unregister(null);
        _show.Dispose();
        _mutex.Dispose();
    }
}
