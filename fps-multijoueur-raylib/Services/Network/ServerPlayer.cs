namespace DeadOpsArcade3D.Services.Network;

using System.Buffers.Binary;
using System.Net;
using System.Security.Cryptography;

/// <summary>A player connected to the server. Protected by the lock of ServerGame</summary>
internal sealed class ServerPlayer
{
    private readonly Connection _connection;

    /// <summary>Creates a player who has not entered the game yet</summary>
    public ServerPlayer(int id, Connection connection)
    {
        _connection = connection;
        Id = id;
        Output = new SendQueue(connection.Send, connection.Dispose);
    }

    /// <summary>Number of the player</summary>
    public int Id { get; }

    /// <summary>Secret of the datagrams of the player</summary>
    public ulong Token { get; } = BinaryPrimitives.ReadUInt64LittleEndian(RandomNumberGenerator.GetBytes(sizeof(ulong)));

    /// <summary>Messages to the player on the main connection</summary>
    public SendQueue Output { get; }

    /// <summary>True once the player has asked to enter the game</summary>
    public bool HasJoined { get; set; }

    /// <summary>Name chosen by the player</summary>
    public string Nickname { get; set; } = "";

    /// <summary>Character chosen by the player</summary>
    public int Skin { get; set; }

    /// <summary>Number of players killed</summary>
    public int Kills { get; set; }

    /// <summary>Number of deaths</summary>
    public int Deaths { get; set; }

    /// <summary>Last state, as written in the snapshots. Means nothing if Sequence is 0</summary>
    public byte[] State { get; } = new byte[MovementFormat.STATE_SIZE];

    /// <summary>Number of the last state, 0 if there is none yet: the older ones are ignored</summary>
    public int Sequence { get; set; }

    /// <summary>True if the snapshots sent by UDP arrive</summary>
    public bool Hears { get; set; }

    /// <summary>Where the datagrams of the player come from, null if there is none yet</summary>
    public IPEndPoint? Address { get; set; }

    /// <summary>Time of the last datagram of the player</summary>
    public long LastDatagram { get; set; }

    /// <summary>Waits for the next message on the main connection</summary>
    /// <returns>Null once the player has left</returns>
    public Message? Read()
    {
        return _connection.Read();
    }
}
