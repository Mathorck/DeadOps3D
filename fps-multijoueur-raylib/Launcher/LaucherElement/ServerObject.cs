using System.Numerics;
using DeadOpsArcade3D.Multiplayer;
using static Raylib_cs.Raylib;

namespace DeadOpsArcade3D.Launcher.LauncherElement;

/// <summary>
///     Une ligne de la liste des serveurs
/// </summary>
public class ServerObject
{
    private readonly ServeurTrouve serveur;
    private readonly Rectangle rec;

    /// <param name="serveur">Partie trouvée sur le réseau</param>
    /// <param name="i">Position dans la liste</param>
    public ServerObject(ServeurTrouve serveur, int i)
    {
        this.serveur = serveur;
        rec = new Rectangle(
            GetScreenWidth() / 2 - Launcher.btnServerWidth / 2,
            Launcher.TopMenuHeight + (i + 1) * (Launcher.btnServerHeight + Launcher.spaceBetweenServer),
            Launcher.btnServerWidth,
            Launcher.btnServerHeight
        );
    }

    /// <summary>
    ///     Vérifie si la position de la souris entre en collision avec le rectangle du serveur.
    /// </summary>
    public bool CheckCollision(Vector2 mousePosition)
    {
        return CheckCollisionPointRec(mousePosition, rec);
    }

    public void Draw()
    {
        DrawRectangleRec(rec, CheckCollision(GetMousePosition()) ? Color.Gray : Color.DarkGray);

        int police = Launcher.FONT_SIZE * 3 / 4, y = (int)(rec.Y + rec.Height / 2) - police / 2;
        string joueurs = serveur.NbJoueurs == 1 ? "1 joueur" : $"{serveur.NbJoueurs} joueurs";
        DrawText(serveur.Nom, (int)rec.X + police, y, police, Color.White);
        DrawText(serveur.Ip, (int)(rec.X + rec.Width * 0.52f), y, police, Color.LightGray);
        DrawText(joueurs, (int)(rec.X + rec.Width) - MeasureText(joueurs, police) - police, y, police, Color.White);
    }
}
