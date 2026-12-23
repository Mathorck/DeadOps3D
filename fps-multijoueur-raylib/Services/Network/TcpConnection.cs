namespace DeadOpsArcade3D.Services.Network;

using System.Net.Sockets;
using System.Text;

/// <summary>A player of the PC version: one message per line</summary>
internal class TcpConnection : Connection
{
    private readonly TcpClient _client;
    private readonly StreamReader _input;

    /// <summary>Creates the connection</summary>
    public TcpConnection(TcpClient client)
    {
        _client = client;
        _input = new StreamReader(client.GetStream(), Encoding.UTF8);
    }

    /// <inheritdoc />
    public override string? Read()
    {
        return _input.ReadLine();
    }

    /// <inheritdoc />
    public override Task Send(string message)
    {
        return _client.GetStream().WriteAsync(Encoding.UTF8.GetBytes(message + "\n")).AsTask();
    }

    /// <inheritdoc />
    public override void Dispose()
    {
        _client.Dispose();
    }
}
