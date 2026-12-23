namespace DeadOpsArcade3D.Services.Network;

using System.Globalization;
using System.Numerics;
using DeadOpsArcade3D.Models.Dtos;
using DeadOpsArcade3D.Models.Entities;
using DeadOpsArcade3D.Models.Enums;

/// <summary>
///     Text of the messages, the same for PC and web players:
///     client to server: x,y,z,dx,dy,dz,nickname,fired,anim,frame,skin,feet
///     server to client: id,x,y,z,dx,dy,dz,nickname,fired,anim,frame,skin,feet;id,x,y,...
/// </summary>
public static class PlayerMessage
{
    /// <summary>Number of fields sent by a client. The server adds the id</summary>
    public const int FIELD_COUNT = 12;

    /// <summary>Position of the "fired" field in the message of a client</summary>
    public const int FIRED_FIELD = 7;

    private static readonly char[] _separators = { ',', ';', '\n', '\r' };

    /// <summary>Message of a client, without the end of the line</summary>
    public static string Write(LocalPlayer player, bool fired)
    {
        Vector3 p = player.Position, d = player.Direction;
        // InvariantCulture: always a dot in numbers, whatever the language of the PC
        return string.Create(CultureInfo.InvariantCulture,
            $"{p.X:0.###},{p.Y:0.###},{p.Z:0.###},{d.X:0.####},{d.Y:0.####},{d.Z:0.####},{Sanitize(player.Name)},{(fired ? 1 : 0)},{(int)player.Animation},{player.AnimationFrame},{(int)player.Skin},{player.Feet:0.###}");
    }

    /// <summary>Reads a message of the server. What is not valid is ignored</summary>
    public static DtoPlayerState[] Read(string line)
    {
        string[] players = line.Split(';', StringSplitOptions.RemoveEmptyEntries);
        List<DtoPlayerState> states = new(players.Length);
        Span<float> n = stackalloc float[6];
        foreach (string player in players)
        {
            string[] p = player.Split(',');
            if (p.Length != FIELD_COUNT + 1 || !int.TryParse(p[0], out int id)) continue;

            bool valid = true;
            for (int i = 0; i < 6; i++)
                valid &= float.TryParse(p[i + 1], NumberStyles.Float, CultureInfo.InvariantCulture, out n[i]) && float.IsFinite(n[i]);
            Vector3 direction = new(n[3], n[4], n[5]);
            if (!valid || direction.LengthSquared() < 0.01f || !int.TryParse(p[9], out int animation) || !int.TryParse(p[10], out int frame) || !int.TryParse(p[11], out int skin) ||
                !float.TryParse(p[12], NumberStyles.Float, CultureInfo.InvariantCulture, out float feet) || !float.IsFinite(feet)) continue;
            if (!Enum.IsDefined((PlayerSkin)skin)) skin = (int)PlayerSkin.Robot;

            states.Add(new DtoPlayerState(id, new Vector3(n[0], n[1], n[2]), Vector3.Normalize(direction), p[7], p[8] == "1", (AnimationState)animation, frame, (PlayerSkin)skin, feet));
        }
        return states.ToArray();
    }

    /// <summary>A nickname must not contain the message separators</summary>
    private static string Sanitize(string nickname)
    {
        return nickname.IndexOfAny(_separators) < 0 ? nickname : string.Concat(nickname.Split(_separators));
    }
}
