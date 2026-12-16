namespace TraysFuneral.Core.Abstractions;

/// <summary>What Windows says about the internet connection, so automatic update checks can leave metered ones alone.</summary>
public interface INetworkStatus
{
    /// <summary>Reads the connection the PC uses for the internet now.</summary>
    NetworkState Current { get; }
}

/// <summary>The internet connection, as far as automatic update checks care.</summary>
public enum NetworkState
{
    /// <summary>A connection with no data limit.</summary>
    Unrestricted,

    /// <summary>A metered connection (set by the user or the network), roaming, or near or over its data limit.</summary>
    Metered,

    /// <summary>No internet connection.</summary>
    Offline,
}
