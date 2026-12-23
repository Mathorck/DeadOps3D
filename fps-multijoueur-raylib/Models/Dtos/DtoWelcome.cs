namespace DeadOpsArcade3D.Models.Dtos;

using DeadOpsArcade3D.Interfaces;

/// <summary>The server accepts us in the game</summary>
public sealed record DtoWelcome : IServerMessage
{
    /// <summary>Creates the message</summary>
    public DtoWelcome(int id, string token)
    {
        Id = id;
        Token = token;
    }

    /// <summary>Our own number</summary>
    public int Id { get; }

    /// <summary>Secret written in our datagrams, so nobody else can move our player</summary>
    public string Token { get; }
}
