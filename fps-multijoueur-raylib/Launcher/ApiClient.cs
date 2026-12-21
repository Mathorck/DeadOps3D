using System.Net.Http.Json;
using System.Text.Json;

namespace DeadOpsArcade3D.Launcher;

internal static class ApiClient
{
    private static readonly HttpClient Http = new() { Timeout = TimeSpan.FromSeconds(5) };
    private static string baseUrl = "http://127.0.0.1:5080";

    public static void LoadConfiguration()
    {
        string path = Path.Combine("ressources", "api.txt");
        if (!File.Exists(path))
            return;

        string configured = File.ReadAllText(path).Trim().TrimEnd('/');
        if (Uri.TryCreate(configured, UriKind.Absolute, out Uri? uri) &&
            (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps))
            baseUrl = configured;
    }

    public static AuthResult Login(string username, string password) =>
        Send<AuthResult>(Http.PostAsJsonAsync($"{baseUrl}/api/auth/login",
            new Credentials(username, password)));

    public static AuthResult Register(string username, string password) =>
        Send<AuthResult>(Http.PostAsJsonAsync($"{baseUrl}/api/auth/register",
            new Credentials(username, password)));

    public static List<ServerInfo> GetServers() =>
        Send<List<ServerInfo>>(Http.GetAsync($"{baseUrl}/api/servers"));

    public static void RegisterServer(string name, string ip) =>
        Send<object>(Http.PostAsJsonAsync($"{baseUrl}/api/servers",
            new RegisterServerRequest(name, ip)));

    public static void DeleteServer(int id) =>
        Send<object>(Http.DeleteAsync($"{baseUrl}/api/servers/{id}"));

    private static T Send<T>(Task<HttpResponseMessage> request)
    {
        using HttpResponseMessage response = request.GetAwaiter().GetResult();
        string body = response.Content.ReadAsStringAsync().GetAwaiter().GetResult();
        if (!response.IsSuccessStatusCode)
        {
            ApiError? error = JsonSerializer.Deserialize<ApiError>(body);
            throw new InvalidOperationException(error?.Error ?? "Le serveur API a refusé la requête.");
        }

        if (typeof(T) == typeof(object))
            return (T)(object)new object();

        T? result = JsonSerializer.Deserialize<T>(body);
        return result ?? throw new InvalidOperationException("Réponse API invalide.");
    }

    private sealed record Credentials(string Username, string Password);
    private sealed record RegisterServerRequest(string Name, string Ip);
    private sealed record ApiError(string Error);

    public sealed record AuthResult(int Id, string Pseudo);
    public sealed record ServerInfo(int Id, string Ip, string Nom, int Nombre_Joueur);
}
