namespace DeadOpsArcade3D.Services.Network;

using System.Net.Sockets;
using System.Text;

/// <summary>A player of the PC version: one message per line</summary>
internal class TcpConnection : Connection
{
    private readonly TcpClient _client;
    private readonly NetworkStream _stream;
    private readonly StreamReader _input;
    private readonly StringBuilder _line = new();

    /// <summary>Creates the connection</summary>
    public TcpConnection(TcpClient client)
    {
        _client = client;
        _stream = client.GetStream();
        _input = new StreamReader(_stream, Encoding.UTF8);
    }

    /// <inheritdoc />
    public override Message? Read()
    {
        _line.Clear();
        while (_line.Length <= ClientMessage.MAX_SIZE)
        {
            int character = _input.Read();
            if (character < 0) return null;
            if (character == '\n') return Message.FromLine(_line.ToString());
            _line.Append((char)character);
        }
        return null;
    }

    /// <inheritdoc />
    public override Task Send(Message message)
    {
        return _stream.WriteAsync(message.ToLine()).AsTask();
    }

    /// <inheritdoc />
    public override void Dispose()
    {
        _client.Dispose();
    }
}
