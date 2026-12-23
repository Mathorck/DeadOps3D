namespace DeadOpsArcade3D.Models.Dtos;

/// <summary>A game found on the local network</summary>
public readonly record struct DtoFoundServer
{
    /// <summary>Creates the description of a game</summary>
    public DtoFoundServer(Guid id, string ip, int port, string name, int playerCount)
    {
        Id = id;
        Ip = ip;
        Port = port;
        Name = name;
        PlayerCount = playerCount;
    }

    /// <summary>Unique number, to recognise a server that replies from two addresses</summary>
    public Guid Id { get; }

    /// <summary>IP address to connect to</summary>
    public string Ip { get; init; }

    /// <summary>TCP port of the game</summary>
    public int Port { get; }

    /// <summary>Name chosen by the host</summary>
    public string Name { get; }

    /// <summary>Number of players already connected</summary>
    public int PlayerCount { get; }
}
