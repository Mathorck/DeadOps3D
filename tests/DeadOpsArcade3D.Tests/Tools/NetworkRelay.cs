namespace DeadOpsArcade3D.Tests.Tools;

using System.Net;
using System.Net.Sockets;

/// <summary>Stands between one player and the server, to imitate a firewall or a bad network. Needs no administrator rights</summary>
public sealed class NetworkRelay : IDisposable
{
    private readonly int _serverPort;
    private readonly TcpListener _listener;
    private readonly List<TcpClient> _connections = new(); // also its own lock
    private readonly UdpClient? _playerSide; // null if UDP is refused
    private readonly UdpClient? _serverSide;
    private volatile IPEndPoint? _player;
    private volatile bool _isStopped, _isUdpLost, _isUnplugged;
    private long _tcpBytes, _datagramsToServer, _datagramsToPlayer;

    /// <summary>Opens a port that leads to the server</summary>
    /// <param name="serverPort">Port of the server</param>
    /// <param name="hasUdp">False to refuse UDP: nothing listens to this port</param>
    public NetworkRelay(int serverPort, bool hasUdp)
    {
        _serverPort = serverPort;
        Port = Ports.FindFree();
        _listener = new TcpListener(IPAddress.Loopback, Port);
        _listener.Start();
        Start(AcceptConnections);
        if (!hasUdp) return;

        _playerSide = new UdpClient(new IPEndPoint(IPAddress.Loopback, Port));
        _serverSide = new UdpClient(new IPEndPoint(IPAddress.Loopback, 0));
        _serverSide.Connect(IPAddress.Loopback, serverPort);
        Start(() => Repeat(SendToServer));
        Start(() => Repeat(SendToPlayer));
    }

    /// <summary>Port to use instead of the one of the server</summary>
    public int Port { get; }

    /// <summary>True to lose all the datagrams, without telling anybody</summary>
    public bool IsUdpLost
    {
        get => _isUdpLost;
        set => _isUdpLost = value;
    }

    /// <summary>True to also lose what uses TCP, like a cable that is unplugged: nobody is told. Cannot be repaired</summary>
    public bool IsUnplugged
    {
        get => _isUnplugged;
        set => _isUnplugged = value;
    }

    /// <summary>Data sent by TCP, in both directions</summary>
    public long TcpBytes => Interlocked.Read(ref _tcpBytes);

    /// <summary>Number of datagrams of the player that were sent to the server</summary>
    public long DatagramsToServer => Interlocked.Read(ref _datagramsToServer);

    /// <summary>Number of datagrams of the server that were sent to the player</summary>
    public long DatagramsToPlayer => Interlocked.Read(ref _datagramsToPlayer);

    /// <summary>Closes the connections, which both sides notice at once</summary>
    public void Cut()
    {
        lock (_connections)
            foreach (TcpClient connection in _connections)
                connection.Dispose();
    }

    /// <inheritdoc />
    public void Dispose()
    {
        _isStopped = true;
        _listener.Stop();
        _playerSide?.Dispose();
        _serverSide?.Dispose();
        Cut();
    }

    private static void Start(Action action)
    {
        new Thread(() => action()) { IsBackground = true }.Start();
    }

    /// <summary>Repeats an action until the end, whatever happens to a datagram</summary>
    private void Repeat(Action action)
    {
        while (!_isStopped)
            try
            {
                action();
            }
            catch (Exception e) when (e is SocketException or InvalidOperationException)
            {
                // The relay is closed, or on Windows the previous datagram has reached nobody
            }
    }

    private void AcceptConnections()
    {
        Repeat(() =>
        {
            TcpClient player = _listener.AcceptTcpClient(), server = new();
            player.NoDelay = server.NoDelay = true;
            server.Connect(IPAddress.Loopback, _serverPort);
            lock (_connections)
            {
                _connections.Add(player);
                _connections.Add(server);
            }
            if (_isStopped) Cut();
            Start(() => Copy(player, server));
            Start(() => Copy(server, player));
        });
    }

    private void Copy(TcpClient from, TcpClient to)
    {
        byte[] buffer = new byte[4096];
        try
        {
            while (from.GetStream().Read(buffer) is > 0 and var size)
            {
                if (IsUnplugged) continue;
                to.GetStream().Write(buffer, 0, size);
                Interlocked.Add(ref _tcpBytes, size);
            }
        }
        catch (Exception e) when (e is IOException or InvalidOperationException)
        {
        }
        from.Dispose();
        to.Dispose();
    }

    private void SendToServer()
    {
        IPEndPoint sender = new(IPAddress.Any, 0);
        byte[] data = _playerSide!.Receive(ref sender);
        _player = sender;
        if (IsUdpLost || IsUnplugged) return;
        _serverSide!.Send(data);
        Interlocked.Increment(ref _datagramsToServer);
    }

    private void SendToPlayer()
    {
        IPEndPoint sender = new(IPAddress.Any, 0);
        byte[] data = _serverSide!.Receive(ref sender);
        if (IsUdpLost || IsUnplugged || _player is not { } player) return;
        _playerSide!.Send(data, player);
        Interlocked.Increment(ref _datagramsToPlayer);
    }
}
