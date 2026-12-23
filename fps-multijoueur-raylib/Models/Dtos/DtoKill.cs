namespace DeadOpsArcade3D.Models.Dtos;

using DeadOpsArcade3D.Interfaces;

/// <summary>A player has killed another one. Either of them can be us</summary>
public sealed record DtoKill : IServerMessage
{
    /// <summary>Creates the message</summary>
    public DtoKill(int killerId, int victimId, int kills, int deaths)
    {
        KillerId = killerId;
        VictimId = victimId;
        Kills = kills;
        Deaths = deaths;
    }

    /// <summary>Player who killed</summary>
    public int KillerId { get; }

    /// <summary>Player who died</summary>
    public int VictimId { get; }

    /// <summary>Total number of kills of the killer</summary>
    public int Kills { get; }

    /// <summary>Total number of deaths of the victim</summary>
    public int Deaths { get; }
}
