using System.Runtime.InteropServices.WindowsRuntime;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Media.Imaging;
using TraysFuneral.Platform;
using TraysFuneral.Views;
using Windows.Graphics.Imaging;
using Windows.Storage.Streams;

namespace TraysFuneral.Screenshots;

/// <summary>
/// Opens the flyout with sample data, saves both pages as PNG files and exits.
/// It never reads or changes the real tray or startup list.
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
            await Task.Delay(SettleTime);
            await SaveAsync(panel, Path.Combine(request.Folder, $"tray-{request.Suffix}.png"));

            panel.ViewModel.ShowStartupPage = true;
            await Task.Delay(SettleTime);
            await SaveAsync(panel, Path.Combine(request.Folder, $"startup-{request.Suffix}.png"));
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
