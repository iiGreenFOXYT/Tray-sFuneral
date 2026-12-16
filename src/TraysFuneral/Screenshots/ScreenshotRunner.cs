using System.Runtime.InteropServices.WindowsRuntime;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Media.Imaging;
using TraysFuneral.Core.ViewModels;
using TraysFuneral.Platform;
using TraysFuneral.Views;
using Windows.Graphics.Imaging;
using Windows.Storage.Streams;

namespace TraysFuneral.Screenshots;

/// <summary>
/// Opens the flyout with sample data, saves each screen as a PNG file and exits: the hub, a search, the hub with both
/// switches on, the memory page, the startup page, the settings page, and the settings page scrolled to Updates (an
/// installed 0.1.0 with 0.1.1 downloaded and waiting for a restart). It never reads or changes the real tray,
/// processes, startup list, settings or registry.
/// </summary>
internal static class ScreenshotRunner
{
    /// <summary>Time for the window to load its sample data and lay out before each capture.</summary>
    private static readonly TimeSpan SettleTime = TimeSpan.FromMilliseconds(1500);

    /// <summary>Runs the capture; the app exits when it is done.</summary>
    public static void Start(ScreenshotRequest request)
    {
        try
        {
            Open(request);
        }
        catch (Exception ex)
        {
            request.WriteError(ex);
            Application.Current.Exit();
        }
    }

    private static void Open(ScreenshotRequest request)
    {
        var services = AppServices.CreateSample();
        var dialogs = new ContentDialogService(services.Text);
        var panel = new FlyoutPanel(services.CreateShell(dialogs), dialogs) { StaysOpen = true };

        // The window loads its data when its content loads, as it does in normal use.
        panel.Activate();
        _ = CaptureAsync(panel, request);
    }

    private static async Task CaptureAsync(FlyoutPanel panel, ScreenshotRequest request)
    {
        try
        {
            Directory.CreateDirectory(request.Folder);
            var shell = panel.ViewModel;
            await Task.Delay(SettleTime);
            await SaveAsync(panel, request, "hub");

            // "st" finds an app and a tool in both languages: the Arabic tools carry English search words too.
            shell.Tray.FilterText = "st";
            await Task.Delay(SettleTime);
            await SaveAsync(panel, request, "search");
            shell.Tray.FilterText = "";

            foreach (var tool in shell.Tray.Tools.Where(t => t.IsSwitch).ToList())
                await shell.Tray.RunToolCommand.ExecuteAsync(tool);
            await Task.Delay(SettleTime);
            await SaveAsync(panel, request, "tools");

            foreach (var page in new[] { ShellPage.Memory, ShellPage.Startup, ShellPage.Settings })
            {
                shell.Navigate(page);
                await Task.Delay(SettleTime);
                await SaveAsync(panel, request, page.ToString().ToLowerInvariant());
            }

            panel.ShowUpdatesSection();
            await Task.Delay(SettleTime);
            await SaveAsync(panel, request, "updates");
        }
        catch (Exception ex)
        {
            request.WriteError(ex);
        }
        finally
        {
            Application.Current.Exit();
        }
    }

    private static Task SaveAsync(Window window, ScreenshotRequest request, string screen)
        => SaveAsync(window, Path.Combine(request.Folder, $"{screen}-{request.Suffix}.png"));

    private static async Task SaveAsync(Window window, string path)
    {
        var bitmap = new RenderTargetBitmap();
        await bitmap.RenderAsync(window.Content);
        var pixels = (await bitmap.GetPixelsAsync()).ToArray();

        using var stream = new InMemoryRandomAccessStream();
        var encoder = await BitmapEncoder.CreateAsync(BitmapEncoder.PngEncoderId, stream);
        encoder.SetPixelData(BitmapPixelFormat.Bgra8, BitmapAlphaMode.Premultiplied,
            (uint)bitmap.PixelWidth, (uint)bitmap.PixelHeight, 96, 96, pixels);
        await encoder.FlushAsync();

        stream.Seek(0);
        await using var file = File.Create(path);
        await stream.AsStreamForRead().CopyToAsync(file);
    }
}
