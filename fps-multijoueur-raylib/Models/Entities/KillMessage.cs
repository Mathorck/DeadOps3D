namespace DeadOpsArcade3D.Models.Entities;

/// <summary>A line of the kill feed: "killer a tué victim"</summary>
public class KillMessage
{
    /// <summary>Creates a line</summary>
    /// <param name="killer">Name of the player who killed</param>
    /// <param name="victim">Name of the player who died</param>
    /// <param name="isLocalKiller">True if the player of this PC killed</param>
    /// <param name="isLocalVictim">True if the player of this PC died</param>
    public KillMessage(string killer, string victim, bool isLocalKiller, bool isLocalVictim)
    {
        Killer = killer;
        Victim = victim;
        IsLocalKiller = isLocalKiller;
        IsLocalVictim = isLocalVictim;
    }

    /// <summary>Name of the player who killed</summary>
    public string Killer { get; }

    /// <summary>Name of the player who died</summary>
    public string Victim { get; }

    /// <summary>True if the player of this PC killed</summary>
    public bool IsLocalKiller { get; }

    /// <summary>True if the player of this PC died</summary>
    public bool IsLocalVictim { get; }

    /// <summary>Seconds since the kill, in game time</summary>
    public float Age { get; set; }
}
