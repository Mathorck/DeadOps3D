using DeadOpsArcade3D.Multiplayer;

namespace DeadOpsArcade3D.Game.GameElement;

public class Weapon
{
    public const float DEGATS = 15f;
    public const int CHARGEUR = 30;

    private readonly Timer fireTimer = new(0.15f);
    private readonly Timer reloadTimer = new(1.5f);

    /// <summary>Tir et rechargement du joueur local</summary>
    public void Update(in Entrees entrees)
    {
        fireTimer.Update(GameLogic.PAS);
        reloadTimer.Update(GameLogic.PAS);

        if (entrees.Tirer && Player.Bullet > 0 && !reloadTimer.IsRunning && !fireTimer.IsRunning)
        {
            Bullet.Tirer(GameLogic.Position, GameLogic.Direction, null);
            Client.Fire();
            Player.Bullet--;
            fireTimer.Start();
            GameLogic.SignalerTir();
        }
        else if ((entrees.Recharger || (entrees.Tirer && Player.Bullet <= 0)) && !reloadTimer.IsRunning && Player.Bullet < CHARGEUR)
        {
            reloadTimer.Start();
            GameLogic.SignalerRechargement();
        }

        if (reloadTimer.IsFinished)
        {
            Player.Bullet = CHARGEUR;
            reloadTimer.Reset();
        }
    }
}
