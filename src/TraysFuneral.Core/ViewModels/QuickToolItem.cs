using CommunityToolkit.Mvvm.ComponentModel;
using TraysFuneral.Core.Abstractions;
using TraysFuneral.Core.Models;
using TraysFuneral.Core.Presentation;

namespace TraysFuneral.Core.ViewModels;

/// <summary>One quick tool in the hub: a switch (show all icons, keep awake) or a button that opens something.</summary>
public sealed partial class QuickToolItem : ObservableObject
{
    private readonly ILocalizer _text;

    /// <summary>Creates the tool, reading its texts from the resource keys <c>Tool&lt;Id&gt;</c>, <c>Tool&lt;Id&gt;Help</c> and <c>Tool&lt;Id&gt;Keywords</c>.</summary>
    public QuickToolItem(QuickToolId id, string icon, ILocalizer text)
    {
        _text = text;
        Id = id;
        Icon = icon;
        Title = text.Get($"Tool{id}");
        Help = text.Get($"Tool{id}Help");
        Keywords = text.Get($"Tool{id}Keywords");
        IsSwitch = id is QuickToolId.ShowAllIcons or QuickToolId.KeepAwake;
    }

    /// <summary>Gets which tool this is.</summary>
    public QuickToolId Id { get; }

    /// <summary>Gets the Saqr Icons name drawn on the tile.</summary>
    public string Icon { get; }

    /// <summary>Gets the short name on the tile.</summary>
    public string Title { get; }

    /// <summary>Gets the sentence in the tooltip that says what the tool does.</summary>
    public string Help { get; }

    /// <summary>Gets extra words the search box matches, in the interface language and in English.</summary>
    public string Keywords { get; }

    /// <summary>Gets whether the tool is a switch with an on and off state.</summary>
    public bool IsSwitch { get; }

    /// <summary>Gets or sets whether a switch is on. Always false for buttons.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(StateText))]
    [NotifyPropertyChangedFor(nameof(AccessibleName))]
    public partial bool IsOn { get; set; }

    /// <summary>Gets "On" or "Off" for a switch, and nothing for a button.</summary>
    public string StateText => IsSwitch ? _text.Get(IsOn ? "ToolStateOn" : "ToolStateOff") : "";

    /// <summary>Gets what Narrator reads: the name, and for a switch its state.</summary>
    public string AccessibleName => IsSwitch ? $"{Title}, {StateText}" : Title;

    /// <summary>Returns whether the search box text matches the tool's name, help or keywords.</summary>
    public bool Matches(string? query) => ListFilter.Matches(query, Title, Help, Keywords);

    /// <summary>Returns <see cref="AccessibleName"/>, which list items use as their name.</summary>
    public override string ToString() => AccessibleName;
}
