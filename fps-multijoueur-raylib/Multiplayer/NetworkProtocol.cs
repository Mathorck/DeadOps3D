using System.Net;
using System.Net.Sockets;
using System.Text.Json;

namespace DeadOpsArcade3D.Multiplayer;

internal static class NetworkProtocol
{
    private const int MaxMessageSize = 64 * 1024;

    public static async Task SendAsync(NetworkStream stream, object message, SemaphoreSlim gate,
        CancellationToken cancellationToken = default)
    {
        byte[] payload = JsonSerializer.SerializeToUtf8Bytes(message);
        if (payload.Length > MaxMessageSize)
            throw new InvalidDataException("Message réseau trop volumineux.");

        byte[] header = BitConverter.GetBytes(IPAddress.HostToNetworkOrder(payload.Length));
        await gate.WaitAsync(cancellationToken);
        try
        {
            await stream.WriteAsync(header, cancellationToken);
            await stream.WriteAsync(payload, cancellationToken);
        }
        finally
        {
            gate.Release();
        }
    }

    public static async Task<T?> ReceiveAsync<T>(NetworkStream stream, CancellationToken cancellationToken = default)
    {
        byte[] header = await ReadExactlyAsync(stream, sizeof(int), cancellationToken);
        int length = IPAddress.NetworkToHostOrder(BitConverter.ToInt32(header));
        if (length <= 0 || length > MaxMessageSize)
            throw new InvalidDataException("Taille de message réseau invalide.");

        return JsonSerializer.Deserialize<T>(
            await ReadExactlyAsync(stream, length, cancellationToken));
    }

    private static async Task<byte[]> ReadExactlyAsync(NetworkStream stream, int length,
        CancellationToken cancellationToken)
    {
        byte[] buffer = new byte[length];
        int offset = 0;
        while (offset < length)
        {
            int read = await stream.ReadAsync(buffer.AsMemory(offset, length - offset), cancellationToken);
            if (read == 0)
                throw new EndOfStreamException("Connexion réseau fermée.");
            offset += read;
        }
        return buffer;
    }
}

internal sealed record PlayerState(
    float X, float Y, float Z,
    float TargetX, float TargetY, float TargetZ,
    string Pseudo, bool Fired, int Animation, int Frame);

internal sealed record Snapshot(Dictionary<int, PlayerState> Players);
