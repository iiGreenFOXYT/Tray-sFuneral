namespace TraysFuneral.Core.Models;

/// <summary>How the tray page orders its list.</summary>
public enum TrayAppOrder
{
    /// <summary>The order the icons have in the notification area.</summary>
    TrayOrder,

    /// <summary>Alphabetical by the name shown.</summary>
    Name,

    /// <summary>Most memory first; apps whose memory is unknown go last.</summary>
    Memory,
}
