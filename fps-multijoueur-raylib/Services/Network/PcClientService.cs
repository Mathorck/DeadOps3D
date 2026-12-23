namespace DeadOpsArcade3D.Services.Network;

using System.Diagnostics.CodeAnalysis;
using System.Numerics;
using DeadOpsArcade3D.Helpers;
using DeadOpsArcade3D.Interfaces;
using DeadOpsArcade3D.Interfaces.Services;
using DeadOpsArcade3D.Models.Entities;

/// <summary>Connection of the PC version: direct on the local network, by WebSocket on the online server</summary>
public class PcClientService : IClientService
{
    private readonly IClientService _direct = new ClientService();
    private readonly IClientService _online = new WebClientService();
    private IClientService _current;

    /// <summary>Creates the service, which is not connected</summary>
    public PcClientService()
    {
        _current = _direct;
    }

    /// <inheritdoc />
    public bool IsConnected => _current.IsConnected;

    /// <inheritdoc />
    public Task<bool> Connect(string host, int port)
    {
        _current.Disconnect();
        _current = NetworkHelper.IsOnline(host) ? _online : _direct;
        return _current.Connect(host, port);
    }

    /// <inheritdoc />
    public void Disconnect()
    {
        _current.Disconnect();
    }

    /// <inheritdoc />
    public bool TryReceive([NotNullWhen(true)] out IServerMessage? message)
    {
        return _current.TryReceive(out message);
    }

    /// <inheritdoc />
    public void Join(LocalPlayer player)
    {
        _current.Join(player);
    }

    /// <inheritdoc />
    public void Fire(Vector3 eye, Vector3 direction)
    {
        _current.Fire(eye, direction);
    }

    /// <inheritdoc />
    public void ReportDeath(int killerId)
    {
        _current.ReportDeath(killerId);
    }

    /// <inheritdoc />
    public void Send(LocalPlayer player)
    {
        _current.Send(player);
    }
}
