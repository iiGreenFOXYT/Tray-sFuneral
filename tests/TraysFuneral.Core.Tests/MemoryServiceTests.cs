using TraysFuneral.Core.Models;
using TraysFuneral.Core.Services;
using TraysFuneral.Core.Tests.Fakes;
using TraysFuneral.Core.ViewModels;

namespace TraysFuneral.Core.Tests;

public class MemoryServiceTests
{
    private const long Megabyte = 1024 * 1024;
    private readonly FakeProcessHost _host = new();
    private readonly MemoryService _service;

    public MemoryServiceTests()
    {
        _service = new MemoryService(_host, TestSystem.Guard);
        var chrome = @"C:\Program Files\Google\Chrome\chrome.exe";
        _host.Processes[2000] = new ProcessSnapshot(2000, "chrome", 1, chrome, FakeProcessHost.Started, 400 * Megabyte);
        _host.Processes[2001] = new ProcessSnapshot(2001, "chrome", 1, chrome, FakeProcessHost.Started.AddSeconds(1), 300 * Megabyte);
        _host.Add(2002, "steam", memory: 500 * Megabyte);
        _host.Add(2003, "explorer", path: @"C:\Windows\explorer.exe", memory: 900 * Megabyte);
        _host.Add(2004, "OtherUser", session: 2, memory: 999 * Megabyte);
        _host.Descriptions[chrome] = "Google Chrome";
    }

    [Fact]
    public async Task Lists_programs_by_total_memory_leaving_out_what_may_not_be_touched()
    {
        var groups = await _service.ReadTopAsync(10);

        Assert.Equal(new[] { "Google Chrome", "steam" }, groups.Select(g => g.Name));
        Assert.Equal(700 * Megabyte, groups[0].MemoryBytes);
        Assert.Equal(new[] { 2000, 2001 }, groups[0].Processes.Select(p => p.Pid));
    }

    [Fact]
    public async Task Takes_only_the_count_asked_for()
        => Assert.Single(await _service.ReadTopAsync(1));

    [Fact]
    public async Task Ending_a_program_ends_every_process_oldest_first()
    {
        var chrome = (await _service.ReadTopAsync(10))[0];

        Assert.Equal(2, await _service.EndAsync(chrome));

        Assert.Equal(new[] { 2000, 2001 }, _host.Killed.Select(p => p.Pid));
    }

    [Fact]
    public async Task A_process_whose_id_was_reused_is_left_alone_and_counts_as_ended()
    {
        var chrome = (await _service.ReadTopAsync(10))[0];
        _host.Processes[2001] = new ProcessSnapshot(2001, "notepad", 1, @"C:\notepad.exe", FakeProcessHost.Started);

        Assert.Equal(2, await _service.EndAsync(chrome));

        Assert.Equal(new[] { 2000 }, _host.Killed.Select(p => p.Pid));
    }

    [Fact]
    public async Task The_page_confirms_before_ending_and_names_the_processes()
    {
        var dialogs = new FakeDialogService { Answer = false };
        var viewModel = new MemoryViewModel(_service, dialogs, new FakeLocalizer(), new FakeShellService());
        await viewModel.RefreshCommand.ExecuteAsync(null);

        Assert.Equal("MemoryDetail[MemoryMegabytes[700],ProcessCountTwo[2]]", viewModel.Groups[0].Detail);

        await viewModel.EndGroupCommand.ExecuteAsync(viewModel.Groups[0]);
        Assert.Empty(_host.Killed);
        Assert.Contains("Google Chrome (MemoryDetail[MemoryMegabytes[700],ProcessCountTwo[2]])", Assert.Single(dialogs.Requests).Message);

        dialogs.Answer = true;
        await viewModel.EndGroupCommand.ExecuteAsync(viewModel.Groups[0]);
        Assert.Equal(2, _host.Killed.Count);
        Assert.Equal("StatusEndedOne[Google Chrome]", viewModel.StatusText);
        Assert.Equal("steam", Assert.Single(viewModel.Groups).Name);
    }
}
