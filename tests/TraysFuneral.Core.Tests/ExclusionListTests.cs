using TraysFuneral.Core.Safety;

namespace TraysFuneral.Core.Tests;

public class ExclusionListTests
{
    private const string Windows = @"C:\Windows";

    [Theory]
    [InlineData("explorer")]
    [InlineData("explorer.exe")]
    [InlineData("EXPLORER")]
    [InlineData("csrss")]
    [InlineData("winlogon")]
    [InlineData("lsass")]
    [InlineData("svchost")]
    [InlineData("dwm")]
    [InlineData("ctfmon")]
    [InlineData("SecurityHealthSystray")]
    [InlineData("TraysFuneral")]
    public void Windows_components_and_this_app_are_protected(string name)
        => Assert.True(ExclusionList.IsProtectedProcess(name));

    [Theory]
    [InlineData("Discord")]
    [InlineData("Steam")]
    [InlineData("OneDrive")]
    public void Ordinary_apps_are_not_protected_by_name(string name)
        => Assert.False(ExclusionList.IsProtectedProcess(name));

    [Theory]
    [InlineData(@"C:\Windows\explorer.exe")]
    [InlineData(@"C:\Windows\System32\RuntimeBroker.exe")]
    [InlineData(@"c:\windows\system32\SomeVendorHelper.exe")]
    [InlineData(@"\\?\C:\Windows\System32\foo.exe")]
    [InlineData(@"""C:\Windows\SysWOW64\foo.exe""")]
    public void Anything_in_the_Windows_folder_is_protected(string path)
        => Assert.True(ExclusionList.IsProtected("SomeVendorHelper", path, Windows));

    [Theory]
    [InlineData(@"C:\WindowsApps\Vendor\app.exe")]
    [InlineData(@"C:\Windows.old\app.exe")]
    [InlineData(@"C:\Program Files\WindowsApps\Vendor\app.exe")]
    [InlineData(@"C:\Users\me\AppData\Local\Discord\app-1.0\Discord.exe")]
    public void Folders_that_only_start_with_Windows_are_not_protected(string path)
        => Assert.False(ExclusionList.IsProtected("Discord", path, Windows));

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void A_process_with_an_unreadable_path_is_protected(string? path)
        => Assert.True(ExclusionList.IsProtected("Discord", path, Windows));

    [Fact]
    public void A_protected_name_wins_even_outside_the_Windows_folder()
        => Assert.True(ExclusionList.IsProtected("explorer", @"D:\Tools\explorer.exe", Windows));

    [Theory]
    [InlineData(@"C:\Windows\System32\ctfmon.exe")]
    [InlineData("ctfmon.exe")]
    [InlineData(@"C:\Program Files\Windows Defender\SecurityHealthSystray.exe")]
    public void Startup_targets_that_are_Windows_components_are_protected(string exe)
        => Assert.True(ExclusionList.IsProtectedStartupTarget(exe, Windows));

    [Fact]
    public void Startup_targets_for_ordinary_apps_are_not_protected()
        => Assert.False(ExclusionList.IsProtectedStartupTarget(@"C:\Program Files\Steam\steam.exe", Windows));

    [Theory]
    [InlineData("WhatsApp")]
    [InlineData("WhatsApp Desktop")]
    [InlineData("Bluetooth Devices")]
    [InlineData("BluetoothSettings")]
    [InlineData("WA")]
    public void Owner_hidden_apps_are_hidden(string name)
        => Assert.True(ExclusionList.ShouldHide(name));

    [Theory]
    [InlineData("Malwarebytes")]
    [InlineData("Software Updater")]
    [InlineData("Steam")]
    public void Short_hidden_names_do_not_hide_unrelated_apps(string name)
        => Assert.False(ExclusionList.ShouldHide(name));
}
