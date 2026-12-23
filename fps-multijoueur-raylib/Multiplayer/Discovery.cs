using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Text;

namespace DeadOpsArcade3D.Multiplayer;

/// <summary>A game found on the local network</summary>
public readonly record struct FoundServer(Guid Id, string Ip, int Port, string Name, int PlayerCount);

/// <summary>
///     Finds the games on the local network, without a database or an address to set up (UDP).
///     The launcher asks the whole network "who is hosting a game?" and each server replies:
///     query: DEADOPS?|version
///     reply: DEADOPS!|version|id|port|players|name
/// </summary>
public static class Discovery
{
    public const int PORT = Program.DEFAULT_PORT + 1;
    public const int MAX_NAME_LENGTH = 20;

    /// <summary>Increase it when the format of the game messages changes: different versions do not see each other</summary>
    private const int VERSION = 1;

    private static readonly string query = $"DEADOPS?|{VERSION}";
    private static readonly string replyPrefix = $"DEADOPS!|{VERSION}|";

    /// <summary>Server side: replies to the launchers looking for a game</summary>
    public static void Announce(string name, int gamePort, Func<int> playerCount)
    {
        UdpClient udp;
        try
        {
            udp = new UdpClient(new IPEndPoint(IPAddress.Any, PORT));
        }
        catch (SocketException e)
        {
            // The game still works: players just have to type the IP address
            Client.ConsoleError($"The server will not show up in the list: {e.Message}");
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
                    if (Encoding.UTF8.GetString(udp.Receive(ref launcher)) != query) continue;
                    udp.Send(Encoding.UTF8.GetBytes($"{replyPrefix}{id}|{gamePort}|{playerCount()}|{name}"), launcher);
                }
                catch (SocketException)
                {
                    // On Windows, a launcher closed before our reply causes an error here
                }
        }) { IsBackground = true }.Start();
    }

    /// <summary>Launcher side: keeps searching until Dispose is called</summary>
    public sealed class Search : IDisposable
    {
        private const int INTERVAL_MS = 1000;
        private const int EXPIRY_MS = 3500; // 3 queries without a reply

        private readonly UdpClient udp = new(new IPEndPoint(IPAddress.Any, 0)) { EnableBroadcast = true };
        private readonly Dictionary<Guid, (FoundServer Server, long SeenAt)> found = new();
        private volatile bool stopped;

        public Search()
        {
            new Thread(SendQueries) { IsBackground = true }.Start();
            new Thread(Listen) { IsBackground = true }.Start();
        }

        /// <summary>Games online, sorted by name</summary>
        public FoundServer[] Servers
        {
            get
            {
                long oldest = Environment.TickCount64 - EXPIRY_MS;
                lock (found)
                {
                    return found.Values.Where(t => t.SeenAt >= oldest).Select(t => t.Server)
                        .OrderBy(s => s.Name, StringComparer.CurrentCultureIgnoreCase).ThenBy(s => s.Id).ToArray();
                }
            }
        }

        public void Dispose()
        {
            stopped = true;
            udp.Dispose();
        }

        private void SendQueries()
        {
            byte[] message = Encoding.UTF8.GetBytes(query);
            while (!stopped)
            {
                foreach (IPAddress address in Destinations())
                    try
                    {
                        udp.Send(message, new IPEndPoint(address, PORT));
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
            while (!stopped)
                try
                {
                    IPEndPoint server = new(IPAddress.Any, 0);
                    byte[] data = udp.Receive(ref server);
                    if (Parse(Encoding.UTF8.GetString(data), server.Address) is not { } reply) continue;
                    lock (found)
                    {
                        // On the hosting PC, keep the real address rather than 127.0.0.1
                        if (found.TryGetValue(reply.Id, out var previous) && IPAddress.IsLoopback(server.Address))
                            reply = reply with { Ip = previous.Server.Ip };
                        found[reply.Id] = (reply, Environment.TickCount64);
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
        private static FoundServer? Parse(string message, IPAddress address)
        {
            if (!message.StartsWith(replyPrefix, StringComparison.Ordinal)) return null;
            string[] p = message[replyPrefix.Length..].Split('|', 4);
            if (p.Length != 4 || !Guid.TryParse(p[0], out Guid id) || !ushort.TryParse(p[1], out ushort port) || port == 0 ||
                !ushort.TryParse(p[2], out ushort playerCount)) return null;
            return new FoundServer(id, address.ToString(), port, Sanitize(p[3]), playerCount);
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

    private static string Sanitize(string name)
    {
        name = new string(name.Where(c => !char.IsControl(c)).ToArray()).Trim();
        return name.Length > MAX_NAME_LENGTH ? name[..MAX_NAME_LENGTH] : name;
    }
}
