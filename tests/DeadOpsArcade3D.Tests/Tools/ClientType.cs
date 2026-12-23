namespace DeadOpsArcade3D.Tests.Tools;

/// <summary>The ways to be connected to a game</summary>
public enum ClientType
{
    /// <summary>PC version, with TCP and UDP</summary>
    PcUdp,

    /// <summary>PC version, but a firewall blocks UDP</summary>
    PcTcp,

    /// <summary>Web version, with a WebSocket</summary>
    Web
}
