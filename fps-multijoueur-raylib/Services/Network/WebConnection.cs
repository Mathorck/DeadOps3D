namespace DeadOpsArcade3D.Services.Network;

using System.Net.Sockets;
using System.Net.WebSockets;
using System.Security.Cryptography;
using System.Text;

/// <summary>A player of the web version: one message per WebSocket message, the only connection a browser can open</summary>
internal class WebConnection : Connection
{
    private const int MAX_MESSAGE_SIZE = 1024;

    // Fixed value of the WebSocket standard (RFC 6455)
    private const string STANDARD_KEY = "258EAFA5-E914-47DA-95CA-C5AB0DC85B11";

    private readonly TcpClient _client;
    private readonly WebSocket _socket;
    private readonly byte[] _buffer = new byte[MAX_MESSAGE_SIZE];

    private WebConnection(TcpClient client)
    {
        _client = client;
        _socket = WebSocket.CreateFromStream(client.GetStream(), new WebSocketCreationOptions { IsServer = true });
    }

    /// <summary>Accepts a browser, once the first line of its HTTP request has been read</summary>
    /// <param name="client">Connection of the browser</param>
    /// <param name="headers">Other lines of the request</param>
    /// <returns>Null if this is not a request to play, for example a page opened at this address</returns>
    public static WebConnection? Accept(TcpClient client, IEnumerable<string> headers)
    {
        const string KEY = "Sec-WebSocket-Key:";
        string? key = headers.FirstOrDefault(line => line.StartsWith(KEY, StringComparison.OrdinalIgnoreCase))?[KEY.Length..].Trim();
        string answer = key == null
            ? "HTTP/1.1 400 Bad Request\r\nConnection: close\r\nContent-Length: 0\r\n\r\n"
            : "HTTP/1.1 101 Switching Protocols\r\nUpgrade: websocket\r\nConnection: Upgrade\r\nSec-WebSocket-Accept: " +
              Convert.ToBase64String(SHA1.HashData(Encoding.ASCII.GetBytes(key + STANDARD_KEY))) + "\r\n\r\n";
        client.GetStream().Write(Encoding.ASCII.GetBytes(answer));
        return key == null ? null : new WebConnection(client);
    }

    /// <inheritdoc />
    public override string? Read()
    {
        int size = 0;
        while (true)
        {
            // A message that is too long is not one of ours
            if (size == _buffer.Length) return null;
            WebSocketReceiveResult result = _socket.ReceiveAsync(new ArraySegment<byte>(_buffer, size, _buffer.Length - size), CancellationToken.None).GetAwaiter().GetResult();
            if (result.MessageType == WebSocketMessageType.Close) return null;
            size += result.Count;
            if (result.EndOfMessage) return Encoding.UTF8.GetString(_buffer, 0, size);
        }
    }

    /// <inheritdoc />
    public override Task Send(string message)
    {
        return _socket.SendAsync(Encoding.UTF8.GetBytes(message), WebSocketMessageType.Text, true, CancellationToken.None);
    }

    /// <inheritdoc />
    public override void Dispose()
    {
        _socket.Dispose();
        _client.Dispose();
    }
}
