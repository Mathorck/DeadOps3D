namespace DeadOpsArcade3D.Models.Dtos;

using DeadOpsArcade3D.Interfaces;
using DeadOpsArcade3D.Models.Enums;

/// <summary>Another player is in the game: was already there, or has just arrived</summary>
public sealed record DtoPlayerJoined : IServerMessage
{
    /// <summary>Creates the message</summary>
    public DtoPlayerJoined(int id, string nickname, PlayerSkin skin, int kills, int deaths)
    {
        Id = id;
        Nickname = nickname;
        Skin = skin;
        Kills = kills;
        Deaths = deaths;
    }

    /// <summary>Number given by the server</summary>
    public int Id { get; }

    /// <summary>Name chosen by the player</summary>
    public string Nickname { get; }

    /// <summary>Character chosen by the player</summary>
    public PlayerSkin Skin { get; }

    /// <summary>Number of players killed</summary>
    public int Kills { get; }

    /// <summary>Number of deaths</summary>
    public int Deaths { get; }
}
