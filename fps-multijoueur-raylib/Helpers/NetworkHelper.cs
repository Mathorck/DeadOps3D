namespace DeadOpsArcade3D.Helpers;

using System.Net.NetworkInformation;
using System.Net.Sockets;

/// <summary>Information about the network of this PC</summary>
public static class NetworkHelper
{
    /// <summary>
    ///     True for a domain name of the internet: it is reached by a secure WebSocket, on the port of the web sites.
    ///     An IP address or the name of a PC of the local network is reached directly
    /// </summary>
    public static bool IsOnline(string host)
    {
        return Uri.CheckHostName(host) == UriHostNameType.Dns && host.Contains('.') && !host.EndsWith(".local", StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>Address the other players use to reach this PC</summary>
    /// <returns>Null if this PC is not on a network</returns>
    public static string? GetLocalAddress()
    {
        try
        {
            // The adapter with a gateway is the real network, not the one of a virtual machine
            return NetworkInterface.GetAllNetworkInterfaces()
                .Where(adapter => adapter.OperationalStatus == OperationalStatus.Up && adapter.NetworkInterfaceType != NetworkInterfaceType.Loopback)
                .Select(adapter => adapter.GetIPProperties())
                .OrderByDescending(properties => properties.GatewayAddresses.Count)
                .SelectMany(properties => properties.UnicastAddresses)
                .FirstOrDefault(info => info.Address.AddressFamily == AddressFamily.InterNetwork)?.Address.ToString();
        }
        catch (NetworkInformationException)
        {
            return null;
        }
    }
}
