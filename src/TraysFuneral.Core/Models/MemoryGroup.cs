namespace TraysFuneral.Core.Models;

/// <summary>
/// One program's processes in the signed-in user's session, added up, as shown on the memory page.
/// </summary>
public sealed class MemoryGroup
{
    /// <summary>Gets the name shown: the program's file description, or its process name.</summary>
    public required string Name { get; init; }

    /// <summary>Gets the program's full path.</summary>
    public required string ExePath { get; init; }

    /// <summary>Gets the working set of all the program's processes together, in bytes.</summary>
    public required long MemoryBytes { get; init; }

    /// <summary>Gets the program's processes, the oldest first.</summary>
    public required IReadOnlyList<ProcessSnapshot> Processes { get; init; }

    /// <summary>Gets how many processes the program has.</summary>
    public int ProcessCount => Processes.Count;

    /// <summary>Gets the localized line under the name ("3 processes"). Set by the view model.</summary>
    public string Detail { get; init; } = "";

    /// <summary>Returns the name, which is also what screen readers announce for the row.</summary>
    public override string ToString() => Name;
}
