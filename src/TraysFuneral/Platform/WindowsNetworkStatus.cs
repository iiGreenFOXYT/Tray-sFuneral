using System.Runtime.InteropServices;
using TraysFuneral.Core.Abstractions;
using Windows.Networking.Connectivity;

namespace TraysFuneral.Platform;

/// <summary>
/// <see cref="INetworkStatus"/> from Windows' own view of the internet connection (NetworkInformation): metered when the
/// user or the network set it so (Settings, Network and internet, Metered connection), when roaming, or near or over
/// a data limit. These are the same signals Windows Update uses to hold back downloads.
/// </summary>
internal sealed class WindowsNetworkStatus : INetworkStatus
{
    /// <inheritdoc />
    public NetworkState Current
    {
        get
        {
            try
            {
                var profile = NetworkInformation.GetInternetConnectionProfile();
                if (profile is null)
                    return NetworkState.Offline;

                var cost = profile.GetConnectionCost();
                return cost.Roaming || cost.OverDataLimit || cost.ApproachingDataLimit
                       || cost.NetworkCostType is NetworkCostType.Fixed or NetworkCostType.Variable
                    ? NetworkState.Metered
                    : NetworkState.Unrestricted;
            }
            catch (COMException ex)
            {
                // When Windows cannot say, treat it as metered: an automatic download waits, a click still checks.
                AppLog.Error("Could not read the connection's cost", ex);
                return NetworkState.Metered;
            }
        }
    }
}
