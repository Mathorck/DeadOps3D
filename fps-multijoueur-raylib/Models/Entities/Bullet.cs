namespace DeadOpsArcade3D.Models.Entities;

using System.Numerics;

/// <summary>A bullet in flight</summary>
public class Bullet
{
    /// <summary>Creates a bullet</summary>
    /// <param name="position">Where it starts</param>
    /// <param name="direction">Where it goes (length 1)</param>
    /// <param name="sender">Player who fired, null for the local player</param>
    public Bullet(Vector3 position, Vector3 direction, Player? sender)
    {
        Position = PreviousPosition = position;
        Direction = direction;
        Sender = sender;
    }

    /// <summary>Position now</summary>
    public Vector3 Position { get; set; }

    /// <summary>Position at the previous step, to draw smoothly between the two</summary>
    public Vector3 PreviousPosition { get; set; }

    /// <summary>Where it goes (length 1)</summary>
    public Vector3 Direction { get; }

    /// <summary>Player who fired, null for the local player</summary>
    public Player? Sender { get; }
}
