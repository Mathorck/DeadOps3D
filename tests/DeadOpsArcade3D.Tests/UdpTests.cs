namespace DeadOpsArcade3D.Tests;

using System.Numerics;
using DeadOpsArcade3D.Models.Enums;
using DeadOpsArcade3D.Tests.Tools;

/// <summary>The PC version uses UDP when it works, and TCP when it does not</summary>
public sealed class UdpTests : IDisposable
{
    private const int DATAGRAMS = 15; // half a second

    private readonly TestGame _game = new();
    private readonly NetworkRelay _network;

    /// <summary>Starts a server, and the network of the PC to test</summary>
    public UdpTests()
    {
        _network = new NetworkRelay(_game.Port, true);
    }

    /// <inheritdoc />
    public void Dispose()
    {
        _game.Dispose();
        _network.Dispose();
    }

    /// <summary>Without this test, a PC whose UDP never works would go unnoticed: TCP does the same</summary>
    [Fact]
    public async Task The_movements_of_a_pc_only_use_udp()
    {
        TestPlayer lea = await _game.Join(ClientType.PcUdp, "Lea", relay: _network);
        TestPlayer noe = await _game.Join(ClientType.PcUdp, "Noe");
        await CheckMovements(lea, noe, 1);
        await WaitUntilOnlyUdp();
    }

    /// <summary>The datagrams are lost during the game, then arrive again</summary>
    [Theory]
    [MemberData(nameof(ClientTypes.All), MemberType = typeof(ClientTypes))]
    public async Task Udp_is_lost_then_comes_back(ClientType otherType)
    {
        TestPlayer lea = await _game.Join(ClientType.PcUdp, "Lea", relay: _network);
        TestPlayer noe = await _game.Join(otherType, "Noe");
        await WaitUntilOnlyUdp();

        _network.IsUdpLost = true;
        await CheckMovements(lea, noe, 1);
        await CheckMovements(lea, noe, 2);

        _network.IsUdpLost = false;
        await WaitUntilOnlyUdp();
        await CheckMovements(lea, noe, 3);
        Assert.True(lea.IsConnected && noe.IsConnected);
    }

    private static async Task CheckMovements(TestPlayer lea, TestPlayer noe, int step)
    {
        lea.Move(new Vector3(step, 0.4f, 2), Vector3.UnitX, AnimationState.Walk);
        noe.Move(new Vector3(5, 0.4f, step), Vector3.UnitZ, AnimationState.Dance);
        await Wait.Until(() => noe.Sees(lea), $"movement {step} of the PC reaches the other player");
        await Wait.Until(() => lea.Sees(noe), $"movement {step} of the other player reaches the PC");
    }

    /// <summary>Waits for many datagrams in both directions while TCP carries nothing. A busy PC may need several tries</summary>
    private async Task WaitUntilOnlyUdp()
    {
        long bytes = 0, received = 0, sent = 0;
        Restart();
        await Wait.Until(() =>
        {
            if (_network.TcpBytes != bytes) Restart();
            return _network.DatagramsToPlayer - received >= DATAGRAMS && _network.DatagramsToServer - sent >= DATAGRAMS;
        }, "the movements only use UDP");

        void Restart()
        {
            bytes = _network.TcpBytes;
            received = _network.DatagramsToPlayer;
            sent = _network.DatagramsToServer;
        }
    }
}
