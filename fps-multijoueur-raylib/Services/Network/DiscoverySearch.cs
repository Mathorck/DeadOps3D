namespace DeadOpsArcade3D.Services.Network;

using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Text;
using DeadOpsArcade3D.Interfaces.Services;
using DeadOpsArcade3D.Models.Dtos;
using DeadOpsArcade3D.Models.Settings;

/// <summary>Asks the whole network for games until Dispose is called</summary>
public sealed class DiscoverySearch : IDiscoverySearch
{
    private const int INTERVAL_MS = 1000;
    private const int EXPIRY_MS = 3500; // 3 queries without a reply

    private readonly UdpClient _udp = new(new IPEndPoint(IPAddress.Any, 0)) { EnableBroadcast = true };
    private readonly Dictionary<Guid, (DtoFoundServer Server, long SeenAt)> _found = new();
    private volatile bool _stopped;

    /// <summary>Starts to search, in other threads</summary>
    public DiscoverySearch()
    {
        new Thread(SendQueries) { IsBackground = true }.Start();
        new Thread(Listen) { IsBackground = true }.Start();
    }

    /// <inheritdoc />
    public DtoFoundServer[] Servers
    {
        get
        {
            long oldest = Environment.TickCount64 - EXPIRY_MS;
            lock (_found)
            {
                return _found.Values.Where(t => t.SeenAt >= oldest).Select(t => t.Server)
                    .OrderBy(s => s.Name, StringComparer.CurrentCultureIgnoreCase).ThenBy(s => s.Id).ToArray();
            }
        }
    }

    /// <inheritdoc />
    public void Dispose()
    {
        _stopped = true;
        _udp.Dispose();
    }

    private void SendQueries()
    {
        byte[] message = Encoding.UTF8.GetBytes(DiscoveryService.Query);
        while (!_stopped)
        {
            foreach (IPAddress address in Destinations())
                try
                {
                    _udp.Send(message, new IPEndPoint(address, NetworkSettings.DISCOVERY_PORT));
                }
                catch (SocketException)
                {
                    // This network adapter cannot be used, the others may work
                }
                catch (ObjectDisposedException)
                {
                    return;
                }
            Thread.Sleep(INTERVAL_MS);
        }
    }

    private void Listen()
    {
        while (!_stopped)
            try
            {
                IPEndPoint server = new(IPAddress.Any, 0);
                byte[] data = _udp.Receive(ref server);
                if (Parse(Encoding.UTF8.GetString(data), server.Address) is not { } reply) continue;
                lock (_found)
                {
                    // On the hosting PC, keep the real address rather than 127.0.0.1
                    if (_found.TryGetValue(reply.Id, out var previous) && IPAddress.IsLoopback(server.Address))
                        reply = reply with { Ip = previous.Server.Ip };
                    _found[reply.Id] = (reply, Environment.TickCount64);
                }
            }
            catch (SocketException)
            {
                // Nobody is listening at one of the addresses, or the search is over
            }
            catch (ObjectDisposedException)
            {
                return;
            }
    }

    /// <summary>Returns null if the message is not a valid reply</summary>
    private static DtoFoundServer? Parse(string message, IPAddress address)
    {
        if (!message.StartsWith(DiscoveryService.ReplyPrefix, StringComparison.Ordinal)) return null;
        string[] p = message[DiscoveryService.ReplyPrefix.Length..].Split('|', 4);
        if (p.Length != 4 || !Guid.TryParse(p[0], out Guid id) || !ushort.TryParse(p[1], out ushort port) || port == 0 ||
            !ushort.TryParse(p[2], out ushort playerCount)) return null;
        return new DtoFoundServer(id, address.ToString(), port, DiscoveryService.Sanitize(p[3]), playerCount);
    }

    /// <summary>
    ///     Broadcast address of each network adapter. 255.255.255.255 alone often leaves through a single adapter,
    ///     not always the right one if the PC has a VPN or virtual machines
    /// </summary>
    private static HashSet<IPAddress> Destinations()
    {
        HashSet<IPAddress> addresses = new() { IPAddress.Loopback, IPAddress.Broadcast };
        try
        {
            foreach (NetworkInterface adapter in NetworkInterface.GetAllNetworkInterfaces())
            {
                if (adapter.OperationalStatus != OperationalStatus.Up || adapter.NetworkInterfaceType == NetworkInterfaceType.Loopback) continue;
                foreach (UnicastIPAddressInformation info in adapter.GetIPProperties().UnicastAddresses)
                {
                    if (info.Address.AddressFamily != AddressFamily.InterNetwork || info.PrefixLength is < 8 or > 30) continue;
                    byte[] ip = info.Address.GetAddressBytes(), mask = info.IPv4Mask.GetAddressBytes();
                    for (int i = 0; i < 4; i++) ip[i] |= (byte)~mask[i];
                    addresses.Add(new IPAddress(ip));
                }
            }
        }
        catch (NetworkInformationException)
        {
            // The two basic addresses are still there
        }
        return addresses;
    }
}
