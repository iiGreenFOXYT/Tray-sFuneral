using TraysFuneral.Core.Models;
using TraysFuneral.Core.Safety;

namespace TraysFuneral.Core.Tests.Fakes;

/// <summary>The system the tests pretend to run on.</summary>
internal static class TestSystem
{
    public const int AppPid = 1000;
    public const int UserSession = 1;
    public const string WindowsFolder = @"C:\Windows";

    public static SystemContext Context { get; } = new(AppPid, UserSession, WindowsFolder);

    public static ProcessGuard Guard { get; } = new(Context);
}
