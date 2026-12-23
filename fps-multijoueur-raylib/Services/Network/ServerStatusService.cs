namespace DeadOpsArcade3D.Services.Network;

using System.Globalization;
using DeadOpsArcade3D.Interfaces.Services;
using DeadOpsArcade3D.Models.Enums;
using DeadOpsArcade3D.Models.Settings;

/// <inheritdoc />
public class ServerStatusService : IServerStatusService
{
    private const int INTERVAL_MS = 5000;
    private const int MAX_ANSWER_SIZE = 1024;

    private readonly HttpClient _http = new() { Timeout = TimeSpan.FromSeconds(4), MaxResponseContentBufferSize = MAX_ANSWER_SIZE };
    private readonly string _url;
    private Task _request = Task.CompletedTask;
    private long? _askedAt;

    /// <summary>Creates the service. Nothing is asked before the first Update</summary>
    /// <param name="url">Start of the address, without any path</param>
    public ServerStatusService(string url)
    {
        _url = url + NetworkSettings.STATUS_PATH;
    }

    /// <inheritdoc />
    public ServerState State { get; private set; }

    /// <inheritdoc />
    public int PlayerCount { get; private set; }

    /// <summary>Answer of a server: its version, then its number of players</summary>
    internal static string Write(int playerCount)
    {
        return string.Create(CultureInfo.InvariantCulture, $"{NetworkSettings.PROTOCOL_VERSION},{playerCount}");
    }

    /// <inheritdoc />
    public void Update()
    {
        if (!_request.IsCompleted || Environment.TickCount64 - _askedAt < INTERVAL_MS) return;
        _askedAt = Environment.TickCount64;
        _request = Ask();
    }

    private async Task Ask()
    {
        try
        {
            string[] answer = (await _http.GetStringAsync(_url)).Split(',');
            if (answer.Length != 2 || !int.TryParse(answer[0], out int version) || !int.TryParse(answer[1], out int count))
            {
                State = ServerState.Offline; // something else answers at this address
                return;
            }
            PlayerCount = count;
            State = version == NetworkSettings.PROTOCOL_VERSION ? ServerState.Online : ServerState.OtherVersion;
        }
        catch (Exception e) when (e is HttpRequestException or OperationCanceledException or InvalidOperationException)
        {
            State = ServerState.Offline;
        }
    }
}
