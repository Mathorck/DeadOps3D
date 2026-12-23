using System.Numerics;
using DeadOpsArcade3D.Multiplayer;
using static Raylib_cs.Raylib;

namespace DeadOpsArcade3D.Launcher.LauncherElement;

/// <summary>
///     One row of the server list
/// </summary>
public class ServerObject
{
    private readonly FoundServer server;
    private readonly Rectangle rec;

    /// <param name="server">Game found on the network</param>
    /// <param name="i">Position in the list</param>
    public ServerObject(FoundServer server, int i)
    {
        this.server = server;
        rec = new Rectangle(
            GetScreenWidth() / 2 - Launcher.btnServerWidth / 2,
            Launcher.TopMenuHeight + (i + 1) * (Launcher.btnServerHeight + Launcher.spaceBetweenServer),
            Launcher.btnServerWidth,
            Launcher.btnServerHeight
        );
    }

    /// <summary>
    ///     Checks whether the mouse is over the row.
    /// </summary>
    public bool CheckCollision(Vector2 mousePosition)
    {
        return CheckCollisionPointRec(mousePosition, rec);
    }

    public void Draw()
    {
        DrawRectangleRec(rec, CheckCollision(GetMousePosition()) ? Color.Gray : Color.DarkGray);

        int fontSize = Launcher.FONT_SIZE * 3 / 4, y = (int)(rec.Y + rec.Height / 2) - fontSize / 2;
        string players = server.PlayerCount == 1 ? "1 joueur" : $"{server.PlayerCount} joueurs";
        DrawText(server.Name, (int)rec.X + fontSize, y, fontSize, Color.White);
        DrawText(server.Ip, (int)(rec.X + rec.Width * 0.52f), y, fontSize, Color.LightGray);
        DrawText(players, (int)(rec.X + rec.Width) - MeasureText(players, fontSize) - fontSize, y, fontSize, Color.White);
    }
}
