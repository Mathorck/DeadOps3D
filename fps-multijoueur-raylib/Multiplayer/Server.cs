using System.Collections.Concurrent;
using System.Net;
using System.Net.Sockets;
using System.Text;

namespace DeadOpsArcade3D.Multiplayer;

internal class Server
{
    private const int ENVOIS_PAR_SECONDE = 30;
    private const int CHAMPS = 10;
    private const int CHAMP_TIR = 7;

    private class Joueur
    {
        public required TcpClient Client;
        public Task Envoi = Task.CompletedTask;

        // Protégés par lock(this)
        public string[]? Etat;
        public bool Tir;
    }

    private static readonly ConcurrentDictionary<int, Joueur> joueurs = new();
    private static int clientCounter;

    /// <summary>
    ///     Cela démarre le serveur
    /// </summary>
    /// <param name="port">le ports</param>
    /// <param name="principal">True pour rester bloqué ici (serveur sans jeu)</param>
    public static void StartServer(int port, bool principal)
    {
        TcpListener server = new(IPAddress.Any, port);
        server.Start();
        Client.ConsoleSuccess("Serveur démarré sur le port " + port);

        // Le launcher se connecte ici pour savoir si le serveur est en ligne
        TcpListener ping = new(IPAddress.Any, port + 1);
        ping.Start();

        new Thread(() => { while (true) ping.AcceptTcpClient().Dispose(); }) { IsBackground = true }.Start();
        new Thread(Diffuser) { IsBackground = true }.Start();

        if (principal) AcceptClients(server);
        else new Thread(() => AcceptClients(server)) { IsBackground = true }.Start();
    }

    private static void AcceptClients(TcpListener server)
    {
        while (true)
        {
            TcpClient client = server.AcceptTcpClient();
            client.NoDelay = true;
            int id = clientCounter++;
            Joueur joueur = new() { Client = client };
            joueurs[id] = joueur;
            Client.ConsoleSuccess("Nouveau client connecté : " + id);
            new Thread(() => HandleClient(id, joueur)) { IsBackground = true }.Start();
        }
    }

    /// <summary>Lit les messages d'un joueur et garde seulement le plus récent</summary>
    private static void HandleClient(int id, Joueur joueur)
    {
        try
        {
            using StreamReader entree = new(joueur.Client.GetStream(), Encoding.UTF8);
            while (entree.ReadLine() is { } ligne)
            {
                string[] champs = ligne.Split(',');
                if (champs.Length != CHAMPS || ligne.Contains(';')) continue;
                lock (joueur)
                {
                    joueur.Etat = champs;
                    joueur.Tir |= champs[CHAMP_TIR] == "1"; // gardé jusqu'au prochain envoi, sinon un tir pourrait être perdu
                }
            }
        }
        catch (Exception e) when (e is IOException or ObjectDisposedException)
        {
        }
        Client.ConsoleWarning("Client déconnecté : " + id);
        joueurs.TryRemove(id, out _);
        joueur.Client.Dispose();
    }

    /// <summary>Envoie à chaque joueur l'état de tous les autres, en un seul message</summary>
    private static void Diffuser()
    {
        using PeriodicTimer horloge = new(TimeSpan.FromSeconds(1.0 / ENVOIS_PAR_SECONDE));
        List<(int Id, string Texte)> etats = new();
        StringBuilder message = new();

        while (horloge.WaitForNextTickAsync().AsTask().Result)
        {
            etats.Clear();
            foreach ((int id, Joueur joueur) in joueurs)
                lock (joueur)
                {
                    if (joueur.Etat == null) continue;
                    joueur.Etat[CHAMP_TIR] = joueur.Tir ? "1" : "0";
                    joueur.Tir = false;
                    etats.Add((id, id + "," + string.Join(',', joueur.Etat) + ";"));
                }

            foreach ((int id, Joueur joueur) in joueurs)
            {
                // Un joueur trop lent saute ce message au lieu de bloquer tout le monde
                if (!joueur.Envoi.IsCompleted) continue;

                message.Clear();
                foreach ((int autre, string texte) in etats)
                    if (autre != id)
                        message.Append(texte);
                message.Append('\n');
                joueur.Envoi = Envoyer(joueur, Encoding.UTF8.GetBytes(message.ToString()));
            }
        }
    }

    private static async Task Envoyer(Joueur joueur, byte[] donnees)
    {
        try
        {
            await joueur.Client.GetStream().WriteAsync(donnees);
        }
        catch (Exception e) when (e is IOException or ObjectDisposedException or InvalidOperationException)
        {
            // La déconnexion est gérée dans HandleClient
        }
    }
}
