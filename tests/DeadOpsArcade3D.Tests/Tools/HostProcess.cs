namespace DeadOpsArcade3D.Tests.Tools;

using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using DeadOpsArcade3D.Models.Settings;
using DeadOpsArcade3D.Services.Network;

/// <summary>The game started with "--server" in another process, on its fixed ports: the only server that can be stopped</summary>
public sealed class HostProcess : IDisposable
{
    private readonly Process _process;
    private bool _isStopped;

    /// <summary>Starts the server</summary>
    /// <param name="name">Name shown in the server list</param>
    public HostProcess(string name)
    {
        // Fails here with a clear message if a game is already running on this PC
        TcpListener check = new(IPAddress.Any, NetworkSettings.GAME_PORT);
        check.Start();
        check.Stop();

        ProcessStartInfo start = new(Environment.GetEnvironmentVariable("DOTNET_HOST_PATH") ?? "dotnet") { RedirectStandardOutput = true, UseShellExecute = false };
        start.ArgumentList.Add(typeof(ServerService).Assembly.Location);
        start.ArgumentList.Add("--server");
        start.ArgumentList.Add(name);
        _process = Process.Start(start)!;
        _process.BeginOutputReadLine(); // nobody reads it, but the process must be able to write
    }

    /// <summary>Waits until the players can connect</summary>
    public async Task WaitUntilReady()
    {
        await Wait.Until(() =>
        {
            Assert.False(_process.HasExited, "The server has stopped by itself");
            try
            {
                using TcpClient client = new();
                client.Connect(IPAddress.Loopback, NetworkSettings.GAME_PORT);
                return true;
            }
            catch (SocketException)
            {
                return false;
            }
        }, "the server accepts connections");
    }

    /// <summary>Stops the server without a word, as if the game was closed. Can be called twice</summary>
    public void Dispose()
    {
        if (_isStopped) return;
        _isStopped = true;
        _process.Kill(); // does nothing if it has already stopped
        _process.WaitForExit();
        _process.Dispose();
    }
}
