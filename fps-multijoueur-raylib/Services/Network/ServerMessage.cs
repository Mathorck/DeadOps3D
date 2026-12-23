namespace DeadOpsArcade3D.Services.Network;

using System.Globalization;
using System.Numerics;
using DeadOpsArcade3D.Interfaces;
using DeadOpsArcade3D.Models.Dtos;
using DeadOpsArcade3D.Models.Enums;

/// <summary>
///     Text of the events of the server, the same for PC and web players. The movements are not text, see MovementFormat:
///     W,id,token: answer to J, with the number of the player and the secret of its datagrams (hexadecimal)
///     P,id,nickname,skin,kills,deaths: another player is in the game
///     L,id: another player has left
///     F,id,x,y,z,dx,dy,dz: another player has fired
///     K,killerId,victimId,kills,deaths: kills of the killer, deaths of the victim
/// </summary>
internal static class ServerMessage
{
    /// <summary>Accepts a player</summary>
    public static string Welcome(int id, ulong token)
    {
        return $"W,{id},{token:X16}";
    }

    /// <summary>Describes a player to another one</summary>
    public static string Joined(int id, string nickname, int skin, int kills, int deaths)
    {
        return $"P,{id},{nickname},{skin},{kills},{deaths}";
    }

    /// <summary>A player has left</summary>
    public static string Left(int id)
    {
        return $"L,{id}";
    }

    /// <summary>A player has fired</summary>
    /// <param name="id">Number of the player</param>
    /// <param name="fields">Position and direction, as sent by this player</param>
    public static string Fire(int id, ReadOnlySpan<string> fields)
    {
        return $"F,{id},{string.Join(',', fields)}";
    }

    /// <summary>A player has killed another one</summary>
    public static string Kill(int killerId, int victimId, int kills, int deaths)
    {
        return $"K,{killerId},{victimId},{kills},{deaths}";
    }

    /// <summary>Reads a message of the server</summary>
    /// <returns>Null if it is not valid</returns>
    public static IServerMessage? Read(string message)
    {
        string[] p = message.Split(',');
        if (p.Length < 2 || !int.TryParse(p[1], out int id)) return null;
        switch (p[0], p.Length)
        {
            case ("W", 3) when ulong.TryParse(p[2], NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out ulong token):
                return new DtoWelcome(id, token);
            case ("P", 6) when int.TryParse(p[3], out int skin) && int.TryParse(p[4], out int kills) && int.TryParse(p[5], out int deaths):
                return new DtoPlayerJoined(id, p[2], Enum.IsDefined((PlayerSkin)skin) ? (PlayerSkin)skin : PlayerSkin.Robot, kills, deaths);
            case ("L", 2):
                return new DtoPlayerLeft(id);
            case ("F", 8) when TryReadVectors(p.AsSpan(2), out Vector3 position, out Vector3 direction):
                return new DtoShot(id, position, direction);
            case ("K", 5) when int.TryParse(p[2], out int victim) && int.TryParse(p[3], out int kills) && int.TryParse(p[4], out int deaths):
                return new DtoKill(id, victim, kills, deaths);
            default:
                return null;
        }
    }

    /// <summary>Reads a position, then a direction whose length becomes 1</summary>
    private static bool TryReadVectors(ReadOnlySpan<string> p, out Vector3 position, out Vector3 direction)
    {
        Span<float> n = stackalloc float[6];
        bool isValid = true;
        for (int i = 0; i < n.Length; i++) isValid &= TryRead(p[i], out n[i]);
        position = new Vector3(n[0], n[1], n[2]);
        direction = new Vector3(n[3], n[4], n[5]);
        if (!isValid || direction.LengthSquared() is < 0.01f or > 100f) return false;
        direction = Vector3.Normalize(direction);
        return true;
    }

    private static bool TryRead(string text, out float value)
    {
        return float.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out value) && float.IsFinite(value);
    }
}
