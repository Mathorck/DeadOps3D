using DeadOpsArcade3D.Multiplayer;

namespace DeadOpsArcade3D.Game.GameElement;

public class Weapon
{
    public const float DAMAGE = 15f;
    public const int MAGAZINE_SIZE = 30;

    private readonly Timer fireTimer = new(0.15f);
    private readonly Timer reloadTimer = new(1.5f);

    /// <summary>Shooting and reloading for the local player</summary>
    public void Update(in PlayerInput input)
    {
        fireTimer.Update(GameLogic.STEP);
        reloadTimer.Update(GameLogic.STEP);

        if (input.Fire && Player.Bullet > 0 && !reloadTimer.IsRunning && !fireTimer.IsRunning)
        {
            Bullet.Fire(GameLogic.Position, GameLogic.Direction, null);
            Client.Fire();
            Player.Bullet--;
            fireTimer.Start();
            GameLogic.RaiseFired();
        }
        else if ((input.Reload || (input.Fire && Player.Bullet <= 0)) && !reloadTimer.IsRunning && Player.Bullet < MAGAZINE_SIZE)
        {
            reloadTimer.Start();
            GameLogic.RaiseReloadStarted();
        }

        if (reloadTimer.IsFinished)
        {
            Player.Bullet = MAGAZINE_SIZE;
            reloadTimer.Reset();
        }
    }
}
