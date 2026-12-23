using System.Numerics;
using static Raylib_cs.Raylib;

namespace DeadOpsArcade3D.Game;

/// <summary>
///     Les LED et leur lumière. Tout est calculé une seule fois au chargement
/// </summary>
public static class Lumiere
{
    #region Réglages

    /// <summary>Lumière minimum, pour que personne ne soit invisible dans le noir</summary>
    private static readonly Vector3 ambiante = new(0.40f, 0.41f, 0.48f);

    /// <summary>Une couleur de LED par quart de map</summary>
    private static readonly Vector3[] couleursLed =
    {
        new(0.15f, 0.80f, 1.00f), // cyan
        new(1.00f, 0.22f, 0.70f), // rose
        new(1.00f, 0.52f, 0.12f), // orange
        new(0.35f, 1.00f, 0.35f)  // vert
    };

    private const float DISTANCE_ENTRE_LED = 4.2f;
    private const float PORTEE_LED = 8f;
    private const int PAR_CASE = 4; // précision de la lumière reçue par les joueurs

    #endregion

    private readonly record struct Led(Vector3 Position, Vector3 Normale, Vector3 Couleur);

    private static Led[] leds = Array.Empty<Led>();
    private static Vector3[,] grille = new Vector3[0, 0];
    private static Mesh meshLed;
    private static Material materiauLed;

    /// <summary>Lumière reçue par les joueurs et les balles, vue de dessus</summary>
    public static Texture2D Texture { get; private set; }

    public static void Init()
    {
        leds = PlacerLeds();
        CalculerGrille();
        CreerLeds();
    }

    public static void Unload()
    {
        UnloadMesh(meshLed);
        UnloadTexture(Texture);
    }

    public static void DessinerLeds()
    {
        DrawMesh(meshLed, materiauLed, Matrix4x4.Identity);
    }

    /// <summary>Couleur à donner à l'arme selon la lumière à cet endroit</summary>
    public static Color Teinte(Vector3 position)
    {
        int x = Math.Clamp((int)((position.X - Map.MapPosition.X + 0.5f) * PAR_CASE), 0, grille.GetLength(0) - 1);
        int y = Math.Clamp((int)((position.Z - Map.MapPosition.Z + 0.5f) * PAR_CASE), 0, grille.GetLength(1) - 1);
        Vector3 l = Vector3.Clamp(grille[x, y] * 0.6f + new Vector3(0.3f) + new Vector3(1f, 0.8f, 0.5f) * Psx.LumiereTir, Vector3.Zero, Vector3.One) * 255f;
        return new Color((byte)l.X, (byte)l.Y, (byte)l.Z, (byte)255);
    }

    /// <summary>Pose des LED sur les murs, assez loin les unes des autres. Toujours aux mêmes endroits</summary>
    private static Led[] PlacerLeds()
    {
        List<(Vector3 Position, Vector3 Normale)> places = new();
        for (int x = 0; x < Map.Largeur; x++)
        for (int y = 0; y < Map.Longueur; y++)
        {
            if (Map.EstMur(x, y)) continue;
            foreach ((int dx, int dy) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
                if (Map.EstMur(x + dx, y + dy))
                    places.Add((Map.MapPosition + new Vector3(x + dx * 0.47f, 0.80f, y + dy * 0.47f), new Vector3(-dx, 0, -dy)));
        }

        List<Led> resultat = new();
        Random hasard = new(7);
        foreach ((Vector3 position, Vector3 normale) in places.OrderBy(_ => hasard.Next()).ToList())
        {
            // Une LED cachée derrière un mur ne compte presque pas, sinon certains coins resteraient noirs
            if (resultat.Any(led =>
                {
                    float distance = Vector3.Distance(led.Position, position);
                    return distance < 1.8f || (distance < DISTANCE_ENTRE_LED && Visible(position + normale * 0.12f, led.Position + led.Normale * 0.12f));
                })) continue;
            int quart = (position.X - Map.MapPosition.X > Map.Largeur / 2f ? 1 : 0) + (position.Z - Map.MapPosition.Z > Map.Longueur / 2f ? 2 : 0);
            resultat.Add(new Led(position, normale, couleursLed[quart]));
        }
        return resultat.ToArray();
    }

    /// <summary>Lumière reçue en un point. decale : point légèrement à l'intérieur de la surface, pour tester les ombres</summary>
    public static Vector3 Eclairer(Vector3 point, Vector3 normale, Vector3 decale)
    {
        Vector3 total = ambiante;
        foreach (Led led in leds)
        {
            Vector3 source = led.Position + led.Normale * 0.12f;
            Vector3 vers = source - point;
            float carre = vers.LengthSquared();
            if (carre > PORTEE_LED * PORTEE_LED) continue;

            float angle = normale == Vector3.Zero ? 0.7f : 0.3f + 0.7f * MathF.Max(Vector3.Dot(normale, vers) / MathF.Max(MathF.Sqrt(carre), 0.01f), 0);
            float bord = 1 - carre / (PORTEE_LED * PORTEE_LED);
            float force = 2.1f * angle * bord * bord / (1 + 0.9f * carre);
            if (force < 0.004f || !Visible(decale, source)) continue;
            total += led.Couleur * force;
        }
        return Vector3.Min(total, new Vector3(2f));
    }

    private static bool Visible(Vector3 a, Vector3 b)
    {
        int etapes = (int)(Vector3.Distance(a, b) / 0.08f) + 1;
        for (int i = 0; i <= etapes; i++)
        {
            Vector3 p = Vector3.Lerp(a, b, i / (float)etapes);
            if (Map.EstMur(p.X, p.Z)) return false;
        }
        return true;
    }

    private static void CalculerGrille()
    {
        int l = Map.Largeur * PAR_CASE, h = Map.Longueur * PAR_CASE;
        grille = new Vector3[l, h];
        Parallel.For(0, l, x =>
        {
            for (int y = 0; y < h; y++)
            {
                Vector3 p = Map.MapPosition + new Vector3((x + 0.5f) / PAR_CASE - 0.5f, 0.35f, (y + 0.5f) / PAR_CASE - 0.5f);
                grille[x, y] = Map.EstMur(p.X, p.Z) ? ambiante : Eclairer(p, Vector3.Zero, p);
            }
        });

        Image image = GenImageColor(l, h, Color.Black);
        for (int x = 0; x < l; x++)
        for (int y = 0; y < h; y++)
            ImageDrawPixel(ref image, x, y, VersCouleur(grille[x, y]));
        Texture = LoadTextureFromImage(image);
        SetTextureFilter(Texture, TextureFilter.Bilinear);
        UnloadImage(image);
    }

    /// <summary>La lumière va de 0 à 2, une couleur de 0 à 1</summary>
    public static Color VersCouleur(Vector3 l)
    {
        l = Vector3.Clamp(l / 2f, Vector3.Zero, Vector3.One) * 255f;
        return new Color((byte)l.X, (byte)l.Y, (byte)l.Z, (byte)255);
    }

    private static void CreerLeds()
    {
        Geometrie geometrie = new();
        foreach (Led led in leds)
        {
            Vector3 cote = Vector3.Cross(led.Normale, Vector3.UnitY);
            // Support sombre puis tube allumé
            Boite(geometrie, led.Position - led.Normale * 0.005f, cote * 0.40f, new Vector3(0, 0.045f, 0), led.Normale * 0.025f, new Color(14, 14, 18, 255));
            Boite(geometrie, led.Position + led.Normale * 0.025f, cote * 0.36f, new Vector3(0, 0.022f, 0), led.Normale * 0.015f,
                VersCouleur(Vector3.Lerp(led.Couleur, Vector3.One, 0.22f) * 2f));
        }
        meshLed = geometrie.CreerMesh();
        materiauLed = Geometrie.CreerMateriau(Psx.ShaderMap);
    }

    private static void Boite(Geometrie geometrie, Vector3 centre, Vector3 x, Vector3 y, Vector3 z, Color couleur)
    {
        foreach ((Vector3 n, Vector3 u, Vector3 v) in new[] { (x, y, z), (-x, y, z), (y, x, z), (-y, x, z), (z, x, y), (-z, x, y) })
        {
            Vector3 a = centre + n - u - v, b = centre + n + u - v, c = centre + n + u + v, d = centre + n - u + v;
            if (Vector3.Dot(Vector3.Cross(b - a, c - a), n) < 0) (b, d) = (d, b);
            foreach (Vector3 p in new[] { a, b, c, a, c, d })
                geometrie.Ajouter(new Sommet(p, Vector3.Normalize(n), Vector2.Zero, couleur));
        }
    }
}
