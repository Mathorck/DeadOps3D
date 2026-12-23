namespace DeadOpsArcade3D.Interfaces.Services;

using DeadOpsArcade3D.Models.Dtos;

/// <summary>A search for games in progress. Dispose stops it</summary>
public interface IDiscoverySearch : IDisposable
{
    /// <summary>Games online, sorted by name</summary>
    DtoFoundServer[] Servers { get; }
}
