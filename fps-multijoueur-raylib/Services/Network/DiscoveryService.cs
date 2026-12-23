namespace DeadOpsArcade3D.Services.Network;

using System.Net;
using System.Net.Sockets;
using System.Text;
using DeadOpsArcade3D.Interfaces.Services;
using DeadOpsArcade3D.Models.Settings;

/// <summary>
///     Finds the games on the local network, without a database or an address to set up (UDP).
///     The launcher asks the whole network "who is hosting a game?" and each server replies:
///     query: DEADOPS?|version
///     reply: DEADOPS!|version|id|port|players|name
/// </summary>
public class DiscoveryService : IDiscoveryService
{
    /// <summary>Increase it when the format of the game messages changes: different versions do not see each other</summary>
    private const int VERSION = 1;

    /// <summary>Question sent by the launchers</summary>
    internal static readonly string Query = $"DEADOPS?|{VERSION}";

    /// <summary>Start of every reply</summary>
    internal static readonly string ReplyPrefix = $"DEADOPS!|{VERSION}|";

    private readonly ILogService _log;

    /// <summary>Creates the service</summary>
    public DiscoveryService(ILogService log)
    {
        _log = log;
    }

    /// <inheritdoc />
    public void Announce(string name, int gamePort, Func<int> playerCount)
    {
        UdpClient udp;
        try
        {
            udp = new UdpClient(new IPEndPoint(IPAddress.Any, NetworkSettings.DISCOVERY_PORT));
        }
        catch (SocketException e)
        {
            // The game still works: players just have to type the IP address
            _log.Error($"The server will not show up in the list: {e.SocketErrorCode}");
            return;
        }

        Guid id = Guid.NewGuid();
        name = Sanitize(name);
        new Thread(() =>
        {
            while (true)
                try
                {
                    IPEndPoint launcher = new(IPAddress.Any, 0);
                    if (Encoding.UTF8.GetString(udp.Receive(ref launcher)) != Query) continue;
                    udp.Send(Encoding.UTF8.GetBytes($"{ReplyPrefix}{id}|{gamePort}|{playerCount()}|{name}"), launcher);
                }
                catch (SocketException)
                {
                    // On Windows, a launcher closed before our reply causes an error here
                }
        }) { IsBackground = true }.Start();
    }

    /// <inheritdoc />
    public IDiscoverySearch StartSearch()
    {
        return new DiscoverySearch();
    }

    /// <summary>Removes what a name must not contain, and shortens it</summary>
    internal static string Sanitize(string name)
    {
        name = new string(name.Where(c => !char.IsControl(c)).ToArray()).Trim();
        return name.Length > NetworkSettings.MAX_SERVER_NAME_LENGTH ? name[..NetworkSettings.MAX_SERVER_NAME_LENGTH] : name;
    }
}
