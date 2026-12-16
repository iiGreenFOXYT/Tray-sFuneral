using TraysFuneral.Core.Safety;

namespace TraysFuneral.Core.Tests;

public class StartupCommandTests
{
    [Theory]
    [InlineData(@"""C:\Program Files\Steam\steam.exe"" -silent", @"C:\Program Files\Steam\steam.exe")]
    [InlineData(@"C:\Program Files\App\app.exe --tray", @"C:\Program Files\App\app.exe")]
    [InlineData(@"C:\Windows\system32\ctfmon.exe", @"C:\Windows\system32\ctfmon.exe")]
    [InlineData(@"  ""C:\Tools\a b.EXE""  ", @"C:\Tools\a b.EXE")]
    [InlineData(@"rundll32 shell32.dll,Control_RunDLL", "rundll32")]
    [InlineData(@"""C:\Tools\unterminated", @"C:\Tools\unterminated")]
    public void Finds_the_program_in_a_command_line(string command, string expected)
        => Assert.Equal(expected, StartupCommand.GetExecutable(command));
}
