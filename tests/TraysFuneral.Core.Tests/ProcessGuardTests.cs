using TraysFuneral.Core.Models;
using TraysFuneral.Core.Tests.Fakes;

namespace TraysFuneral.Core.Tests;

public class ProcessGuardTests
{
    private static ProcessSnapshot Process(int pid = 2000, string name = "Discord", int session = TestSystem.UserSession,
        string? path = @"C:\Users\me\AppData\Local\Discord\Discord.exe")
        => new(pid, name, session, path, FakeProcessHost.Started);

    [Fact]
    public void A_user_app_in_the_users_session_may_be_touched()
        => Assert.True(TestSystem.Guard.CanTouch(Process()));

    [Theory]
    [InlineData(0)]
    [InlineData(4)]
    [InlineData(TestSystem.AppPid)]
    public void System_processes_and_this_app_are_refused(int pid)
        => Assert.False(TestSystem.Guard.CanTouch(Process(pid: pid)));

    [Theory]
    [InlineData(-1)]
    [InlineData(0)]
    [InlineData(2)]
    public void Services_other_sessions_and_unknown_sessions_are_refused(int session)
        => Assert.False(TestSystem.Guard.CanTouch(Process(session: session)));

    [Fact]
    public void A_process_without_a_path_is_refused()
        => Assert.False(TestSystem.Guard.CanTouch(Process(path: null)));

    [Fact]
    public void A_process_in_the_windows_folder_is_refused()
        => Assert.False(TestSystem.Guard.CanTouch(Process(name: "Notepad", path: @"C:\Windows\System32\notepad.exe")));

    [Fact]
    public void A_windows_component_is_refused_wherever_it_runs()
        => Assert.False(TestSystem.Guard.CanTouch(Process(name: "explorer", path: @"D:\explorer.exe")));

    [Theory]
    [InlineData(@"C:\Windows\system32\SecurityHealthSystray.exe", true)]
    [InlineData(@"""%windir%\system32\ctfmon.exe""", true)]
    [InlineData(@"""C:\Program Files\Steam\steam.exe"" -silent", false)]
    public void Startup_targets_in_the_windows_folder_are_protected(string command, bool expected)
        => Assert.Equal(expected, TestSystem.Guard.IsProtectedStartupTarget(command));
}
