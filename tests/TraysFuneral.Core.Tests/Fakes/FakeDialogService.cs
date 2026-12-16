using TraysFuneral.Core.Abstractions;
using TraysFuneral.Core.ViewModels;

namespace TraysFuneral.Core.Tests.Fakes;

/// <summary>Answers every confirmation with <see cref="Answer"/> and records what was asked.</summary>
internal sealed class FakeDialogService : IDialogService
{
    public bool Answer { get; set; } = true;

    public bool IsOpen { get; set; }

    public List<ConfirmRequest> Requests { get; } = [];

    public Task<bool> ConfirmAsync(ConfirmRequest request)
    {
        Requests.Add(request);
        return Task.FromResult(Answer);
    }
}
