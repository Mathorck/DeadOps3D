namespace DeadOpsArcade3D.Tests.Tools;

using System.Net;
using System.Net.Sockets;

/// <summary>Finds free ports</summary>
public static class Ports
{
    // Below the ports that the systems give by themselves, so no other connection takes one in the meantime
    private const int FIRST = 20_000;
    private const int LAST = 30_000;

    private static int _next = Random.Shared.Next(FIRST, LAST - 1000);

    /// <summary>Finds a port that is free in TCP and in UDP. Never gives the same one twice</summary>
    public static int FindFree()
    {
        while (_next < LAST)
        {
            int port = _next++;
            if (IsFree(port)) return port;
        }
        throw new InvalidOperationException("No free port");
    }

    private static bool IsFree(int port)
    {
        TcpListener tcp = new(IPAddress.Any, port);
        try
        {
            tcp.Start();
            using UdpClient udp = new(new IPEndPoint(IPAddress.Any, port));
            return true;
        }
        catch (SocketException)
        {
            return false;
        }
        finally
        {
            tcp.Stop();
        }
    }
}
