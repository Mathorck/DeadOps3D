using System.Collections.Concurrent;
using System.Globalization;
using System.Net.Sockets;
using System.Numerics;
using System.Text;
using DeadOpsArcade3D.Game;
using DeadOpsArcade3D.Game.GameElement;

namespace DeadOpsArcade3D.Multiplayer;

/// <summary>Un autre joueur, comme décrit par le serveur</summary>
public readonly record struct EtatJoueur(int Id, Vector3 Position, Vector3 Direction, string Pseudo, bool Tir, int Anim, int Frame);

/// <summary>
///     Messages, un par ligne :
///     client vers serveur : x,y,z,dx,dy,dz,pseudo,tir,anim,frame
///     serveur vers client : id,x,y,z,dx,dy,dz,pseudo,tir,anim,frame;id,x,y,...
/// </summary>
internal class Client
{
    private static readonly ConcurrentQueue<EtatJoueur[]> recus = new();
    private static readonly StringBuilder message = new();
    private static TcpClient client = new();
    private static StreamWriter? sortie;
    private static bool sendFire;

    /// <summary>
    ///     Cela démmarre le Jeu
    /// </summary>
    /// <param name="host">Adresse Ip du serveur</param>
    /// <param name="port"></param>
    public static void StartClient(string host, int port)
    {
        ConsoleWarning("Starting client ...");
        try
        {
            client = new TcpClient { NoDelay = true };
            client.Connect(host, port);
        }
        catch (Exception e)
        {
            ConsoleError($"Failed to connect to {host} \n{e}");
            Launcher.Launcher.Erreur = $"Connexion impossible à {host}";
            Launcher.Launcher.Init();
            return;
        }
        ConsoleSuccess("Connecté au serveur");
        sortie = new StreamWriter(client.GetStream(), new UTF8Encoding(false)) { AutoFlush = false };

        new Thread(ReceiveMessages) { IsBackground = true }.Start();

        GameLoop.StartGame();
    }

    /// <summary>Lit les messages du serveur dans un autre thread. Ils sont appliqués par la logique du jeu</summary>
    private static void ReceiveMessages()
    {
        try
        {
            using StreamReader entree = new(client.GetStream(), Encoding.UTF8);
            while (entree.ReadLine() is { } ligne)
                recus.Enqueue(Lire(ligne));
        }
        catch (Exception e) when (e is IOException or ObjectDisposedException)
        {
        }
        ConsoleWarning("Connexion au serveur terminée");
        recus.Enqueue(Array.Empty<EtatJoueur>());
    }

    private static EtatJoueur[] Lire(string ligne)
    {
        string[] joueurs = ligne.Split(';', StringSplitOptions.RemoveEmptyEntries);
        List<EtatJoueur> etats = new(joueurs.Length);
        Span<float> n = stackalloc float[6];
        foreach (string joueur in joueurs)
        {
            string[] p = joueur.Split(',');
            if (p.Length != 11 || !int.TryParse(p[0], out int id)) continue;

            bool valide = true;
            for (int i = 0; i < 6; i++)
                valide &= float.TryParse(p[i + 1], NumberStyles.Float, CultureInfo.InvariantCulture, out n[i]) && float.IsFinite(n[i]);
            Vector3 direction = new(n[3], n[4], n[5]);
            if (!valide || direction.LengthSquared() < 0.01f || !int.TryParse(p[9], out int anim) || !int.TryParse(p[10], out int frame)) continue;

            etats.Add(new EtatJoueur(id, new Vector3(n[0], n[1], n[2]), Vector3.Normalize(direction), p[7], p[8] == "1", anim, frame));
        }
        return etats.ToArray();
    }

    /// <summary>Donne le prochain message reçu, s'il y en a un</summary>
    public static bool Recevoir(out EtatJoueur[]? etats)
    {
        return recus.TryDequeue(out etats);
    }

    /// <summary>
    ///     Permet d'envoyer les informations du joueur au serveur
    /// </summary>
    public static void SendInfo()
    {
        if (sortie == null) return;

        Vector3 p = GameLogic.Position, d = GameLogic.Direction;
        // InvariantCulture : toujours un point dans les nombres, quelle que soit la langue du PC
        message.Clear().Append(CultureInfo.InvariantCulture,
            $"{p.X:0.###},{p.Y:0.###},{p.Z:0.###},{d.X:0.####},{d.Y:0.####},{d.Z:0.####},{Nettoyer(Player.Nom)},{(sendFire ? 1 : 0)},{Player.AnimIndex},{Player.AnimFrame}\n");
        sendFire = false;
        try
        {
            sortie.Write(message);
            sortie.Flush();
        }
        catch (IOException)
        {
            sortie = null; // serveur arrêté
        }
    }

    /// <summary>Un pseudo ne doit pas contenir les séparateurs des messages</summary>
    private static string Nettoyer(string pseudo)
    {
        return pseudo.IndexOfAny(separateurs) < 0 ? pseudo : string.Concat(pseudo.Split(separateurs));
    }

    private static readonly char[] separateurs = { ',', ';', '\n', '\r' };

    /// <summary>
    ///     Met la variable sendFire à true
    /// </summary>
    public static void Fire()
    {
        sendFire = true;
    }

    #region Console Message

    /// <summary>
    ///     Crée un message d'erreur dans la console
    /// </summary>
    /// <param name="message"></param>
    public static void ConsoleError(string message)
    {
        Consolelog(message, ConsoleColor.Red);
        try
        {
            File.AppendAllText("Errorlog.txt", message + Environment.NewLine);
        }
        catch (IOException)
        {
            // Le journal n'est pas indispensable au jeu
        }
    }

    /// <summary>
    ///     Crée un message d'information dans la console
    /// </summary>
    /// <param name="message"></param>
    public static void ConsoleInfo(string message)
    {
        Consolelog(message, ConsoleColor.White);
    }

    /// <summary>
    ///     Crée un message de succès dans la console
    /// </summary>
    /// <param name="message"></param>
    public static void ConsoleSuccess(string message)
    {
        Consolelog(message, ConsoleColor.Green);
    }

    /// <summary>
    ///     Crée un message d'avertissement dans la console
    /// </summary>
    /// <param name="message"></param>
    public static void ConsoleWarning(string message)
    {
        Consolelog(message, ConsoleColor.Yellow);
    }

    private static void Consolelog(string message, ConsoleColor Color)
    {
        ConsoleColor old = Console.ForegroundColor;
        Console.ForegroundColor = Color;
        Console.WriteLine("INFO: GAME: "+message);
        Console.ForegroundColor = old;
    }

    #endregion
}