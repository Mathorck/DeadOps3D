namespace DeadOpsArcade3D.Interfaces.Services;

using DeadOpsArcade3D.Models.Entities;

/// <summary>Shooting and reloading for the local player</summary>
public interface IWeaponService
{
    /// <summary>The local player fired</summary>
    event Action? Fired;

    /// <summary>The local player starts to reload</summary>
    event Action? ReloadStarted;

    /// <summary>Advances by one step</summary>
    void Update(in PlayerInput input);
}
