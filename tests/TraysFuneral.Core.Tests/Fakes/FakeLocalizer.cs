using TraysFuneral.Core.Abstractions;

namespace TraysFuneral.Core.Tests.Fakes;

/// <summary>Returns the key itself, with any arguments in brackets, so tests can assert on keys.</summary>
internal sealed class FakeLocalizer : ILocalizer
{
    public string Get(string key) => key;

    public string Format(string key, params object[] args) => $"{key}[{string.Join(",", args)}]";
}
