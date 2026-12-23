namespace DeadOpsArcade3D.Services.Network;

using System.Globalization;
using System.Numerics;
using DeadOpsArcade3D.Models.Entities;

/// <summary>
///     Text of the events of a client, the same for PC and web players. The movements are not text, see MovementFormat:
///     J,nickname,skin: enters the game
///     F,x,y,z,dx,dy,dz: has fired
///     K,killerId: was killed by this player
/// </summary>
internal static class ClientMessage
{
    /// <summary>Enters the game</summary>
    public const string JOIN = "J";

    /// <summary>Has fired</summary>
    public const string FIRE = "F";

    /// <summary>Was killed</summary>
    public const string DEATH = "K";

    /// <summary>Longest message accepted by the server</summary>
    public const int MAX_SIZE = 1024;

    private static readonly char[] _separators = { ',', ';' };

    /// <summary>Writes a request to enter the game</summary>
    public static string Join(LocalPlayer player)
    {
        string nickname = new(player.Name.Where(c => !char.IsControl(c) && !_separators.Contains(c)).ToArray());
        return $"{JOIN},{nickname},{(int)player.Skin}";
    }

    /// <summary>Writes a shot</summary>
    public static string Fire(Vector3 eye, Vector3 direction)
    {
        return $"{FIRE},{Write(eye, direction)}";
    }

    /// <summary>Writes the death of the player</summary>
    public static string Death(int killerId)
    {
        return $"{DEATH},{killerId}";
    }

    /// <summary>Cuts a received message into its fields</summary>
    /// <returns>Null if it contains characters that would break the messages for the others</returns>
    public static string[]? Split(string message)
    {
        return message.Any(c => char.IsControl(c) || c == ';') ? null : message.Split(',');
    }

    /// <summary>True if all these fields are real numbers</summary>
    public static bool AreNumbers(ReadOnlySpan<string> fields)
    {
        foreach (string field in fields)
            if (!float.TryParse(field, NumberStyles.Float, CultureInfo.InvariantCulture, out float value) || !float.IsFinite(value))
                return false;
        return true;
    }

    private static string Write(Vector3 p, Vector3 d)
    {
        // InvariantCulture: always a dot in numbers, whatever the language of the PC
        return string.Create(CultureInfo.InvariantCulture, $"{p.X:0.###},{p.Y:0.###},{p.Z:0.###},{d.X:0.####},{d.Y:0.####},{d.Z:0.####}");
    }
}
