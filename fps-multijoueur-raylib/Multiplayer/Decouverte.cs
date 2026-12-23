using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Text;

namespace DeadOpsArcade3D.Multiplayer;

/// <summary>Une partie trouvée sur le réseau local</summary>
public readonly record struct ServeurTrouve(Guid Id, string Ip, int Port, string Nom, int NbJoueurs);

/// <summary>
///     Trouve les parties du réseau local, sans base de données ni adresse à configurer (UDP).
///     Le launcher demande à tout le réseau "qui héberge une partie ?" et chaque serveur lui répond :
///     question : DEADOPS?|version
///     réponse  : DEADOPS!|version|id|port|joueurs|nom
/// </summary>
public static class Decouverte
{
    public const int PORT = Program.DEFAULT_PORT + 1;
    public const int LONGUEUR_NOM = 20;

    /// <summary>À augmenter quand le format des messages du jeu change : les versions différentes ne se voient pas</summary>
    private const int VERSION = 1;

    private static readonly string question = $"DEADOPS?|{VERSION}";
    private static readonly string debutReponse = $"DEADOPS!|{VERSION}|";

    /// <summary>Côté serveur : répond aux launchers qui cherchent une partie</summary>
    public static void Annoncer(string nom, int portJeu, Func<int> nbJoueurs)
    {
        UdpClient udp;
        try
        {
            udp = new UdpClient(new IPEndPoint(IPAddress.Any, PORT));
        }
        catch (SocketException e)
        {
            // On peut encore jouer : il faut juste entrer l'adresse IP à la main
            Client.ConsoleError($"Le serveur ne sera pas visible dans la liste : {e.Message}");
            return;
        }

        Guid id = Guid.NewGuid();
        nom = Nettoyer(nom);
        new Thread(() =>
        {
            while (true)
                try
                {
                    IPEndPoint launcher = new(IPAddress.Any, 0);
                    if (Encoding.UTF8.GetString(udp.Receive(ref launcher)) != question) continue;
                    udp.Send(Encoding.UTF8.GetBytes($"{debutReponse}{id}|{portJeu}|{nbJoueurs()}|{nom}"), launcher);
                }
                catch (SocketException)
                {
                    // Un launcher fermé avant notre réponse provoque une erreur ici sous Windows
                }
        }) { IsBackground = true }.Start();
    }

    /// <summary>Côté launcher : cherche en continu jusqu'à l'appel de Dispose</summary>
    public sealed class Recherche : IDisposable
    {
        private const int INTERVALLE_MS = 1000;
        private const int EXPIRATION_MS = 3500; // 3 questions sans réponse

        private readonly UdpClient udp = new(new IPEndPoint(IPAddress.Any, 0)) { EnableBroadcast = true };
        private readonly Dictionary<Guid, (ServeurTrouve Serveur, long VuA)> trouves = new();
        private volatile bool arrete;

        public Recherche()
        {
            new Thread(Demander) { IsBackground = true }.Start();
            new Thread(Ecouter) { IsBackground = true }.Start();
        }

        /// <summary>Parties en ligne, triées par nom</summary>
        public ServeurTrouve[] Serveurs
        {
            get
            {
                long limite = Environment.TickCount64 - EXPIRATION_MS;
                lock (trouves)
                {
                    return trouves.Values.Where(t => t.VuA >= limite).Select(t => t.Serveur)
                        .OrderBy(s => s.Nom, StringComparer.CurrentCultureIgnoreCase).ThenBy(s => s.Id).ToArray();
                }
            }
        }

        public void Dispose()
        {
            arrete = true;
            udp.Dispose();
        }

        private void Demander()
        {
            byte[] message = Encoding.UTF8.GetBytes(question);
            while (!arrete)
            {
                foreach (IPAddress adresse in Destinations())
                    try
                    {
                        udp.Send(message, new IPEndPoint(adresse, PORT));
                    }
                    catch (SocketException)
                    {
                        // Cette carte réseau n'est pas utilisable, les autres le sont peut-être
                    }
                    catch (ObjectDisposedException)
                    {
                        return;
                    }
                Thread.Sleep(INTERVALLE_MS);
            }
        }

        private void Ecouter()
        {
            while (!arrete)
                try
                {
                    IPEndPoint serveur = new(IPAddress.Any, 0);
                    byte[] donnees = udp.Receive(ref serveur);
                    if (Lire(Encoding.UTF8.GetString(donnees), serveur.Address) is not { } trouve) continue;
                    lock (trouves)
                    {
                        // Sur le PC qui héberge, on garde la vraie adresse plutôt que 127.0.0.1
                        if (trouves.TryGetValue(trouve.Id, out var ancien) && IPAddress.IsLoopback(serveur.Address))
                            trouve = trouve with { Ip = ancien.Serveur.Ip };
                        trouves[trouve.Id] = (trouve, Environment.TickCount64);
                    }
                }
                catch (SocketException)
                {
                    // Personne n'écoute à une des adresses, ou la recherche est terminée
                }
                catch (ObjectDisposedException)
                {
                    return;
                }
        }

        /// <summary>Renvoie null si le message n'est pas une réponse correcte</summary>
        private static ServeurTrouve? Lire(string message, IPAddress adresse)
        {
            if (!message.StartsWith(debutReponse, StringComparison.Ordinal)) return null;
            string[] p = message[debutReponse.Length..].Split('|', 4);
            if (p.Length != 4 || !Guid.TryParse(p[0], out Guid id) || !ushort.TryParse(p[1], out ushort port) || port == 0 ||
                !ushort.TryParse(p[2], out ushort nbJoueurs)) return null;
            return new ServeurTrouve(id, adresse.ToString(), port, Nettoyer(p[3]), nbJoueurs);
        }

        /// <summary>
        ///     Adresse de diffusion de chaque carte réseau. 255.255.255.255 seul ne part souvent que par une carte,
        ///     et pas forcément la bonne si le PC a un VPN ou des machines virtuelles
        /// </summary>
        private static HashSet<IPAddress> Destinations()
        {
            HashSet<IPAddress> adresses = new() { IPAddress.Loopback, IPAddress.Broadcast };
            try
            {
                foreach (NetworkInterface carte in NetworkInterface.GetAllNetworkInterfaces())
                {
                    if (carte.OperationalStatus != OperationalStatus.Up || carte.NetworkInterfaceType == NetworkInterfaceType.Loopback) continue;
                    foreach (UnicastIPAddressInformation info in carte.GetIPProperties().UnicastAddresses)
                    {
                        if (info.Address.AddressFamily != AddressFamily.InterNetwork || info.PrefixLength is < 8 or > 30) continue;
                        byte[] ip = info.Address.GetAddressBytes(), masque = info.IPv4Mask.GetAddressBytes();
                        for (int i = 0; i < 4; i++) ip[i] |= (byte)~masque[i];
                        adresses.Add(new IPAddress(ip));
                    }
                }
            }
            catch (NetworkInformationException)
            {
                // Il reste les deux adresses de base
            }
            return adresses;
        }
    }

    private static string Nettoyer(string nom)
    {
        nom = new string(nom.Where(c => !char.IsControl(c)).ToArray()).Trim();
        return nom.Length > LONGUEUR_NOM ? nom[..LONGUEUR_NOM] : nom;
    }
}
