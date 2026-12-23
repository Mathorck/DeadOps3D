namespace DeadOpsArcade3D.Services.Gameplay;

using DeadOpsArcade3D.Interfaces.Services;
using DeadOpsArcade3D.Models.Entities;

/// <inheritdoc />
public class WeaponService : IWeaponService
{
    private readonly LocalPlayer _player;
    private readonly IBulletService _bullets;
    private readonly IClientService _client;
    private readonly Timer _fireTimer = new(0.15f);
    private readonly Timer _reloadTimer = new(1.5f);

    /// <summary>Creates the weapon of the local player</summary>
    public WeaponService(ILocalPlayerService localPlayer, IBulletService bullets, IClientService client)
    {
        _player = localPlayer.Player;
        _bullets = bullets;
        _client = client;
    }

    /// <inheritdoc />
    public event Action? Fired;

    /// <inheritdoc />
    public event Action? ReloadStarted;

    /// <inheritdoc />
    public void Update(in PlayerInput input)
    {
        _fireTimer.Update(GameplayService.STEP);
        _reloadTimer.Update(GameplayService.STEP);

        if (input.Fire && _player.Ammo > 0 && !_reloadTimer.IsRunning && !_fireTimer.IsRunning)
        {
            _bullets.Fire(_player.Position, _player.Direction, null);
            _client.Fire(_player.Position, _player.Direction);
            _player.Ammo--;
            _fireTimer.Start();
            Fired?.Invoke();
        }
        else if ((input.Reload || (input.Fire && _player.Ammo <= 0)) && !_reloadTimer.IsRunning && _player.Ammo < LocalPlayer.MAGAZINE_SIZE)
        {
            _reloadTimer.Start();
            ReloadStarted?.Invoke();
        }

        if (_reloadTimer.IsFinished)
        {
            _player.Ammo = LocalPlayer.MAGAZINE_SIZE;
            _reloadTimer.Reset();
        }
    }
}
