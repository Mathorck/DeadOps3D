using System.Numerics;
using static Raylib_cs.Raylib;

namespace DeadOpsArcade3D.Game;

/// <summary>
///     Affichage de la map. Elle est découpée en blocs, et seuls les blocs que le joueur peut voir sont dessinés
/// </summary>
public static unsafe class MapRendu
{
    private const int TAILLE_BLOC = 5;
    private const int RAYONS = 1024; // plus fin qu'un pixel de l'image

    private static readonly List<(Mesh Mesh, int X, int Y)> blocs = new();
    private static Material materiau;
    private static bool[,] blocsVisibles = new bool[0, 0];
    private static int[,] vuA = new int[0, 0]; // numéro de la dernière image où chaque case a été vue
    private static int image;

    public static void Init(Image imageMap)
    {
        Mesh source = GenMeshCubicmap(imageMap, Vector3.One);
        int l = (Map.Largeur + TAILLE_BLOC - 1) / TAILLE_BLOC, h = (Map.Longueur + TAILLE_BLOC - 1) / TAILLE_BLOC;
        blocsVisibles = new bool[l, h];
        vuA = new int[Map.Largeur, Map.Longueur];

        // Le calcul de la lumière est long : un groupe de triangles par coeur du processeur
        Sommet[]?[] triangles = new Sommet[source.TriangleCount][];
        Parallel.For(0, source.TriangleCount, t => triangles[t] = Decouper(source, t));

        Geometrie[,] geometries = new Geometrie[l, h];
        foreach (Sommet[]? sommets in triangles)
        {
            if (sommets == null) continue;
            (int x, int y) = CaseDevant(sommets[0].Position, sommets[1].Position, sommets[2].Position, sommets[0].Normale);
            Geometrie geometrie = geometries[x / TAILLE_BLOC, y / TAILLE_BLOC] ??= new Geometrie();
            foreach (Sommet sommet in sommets) geometrie.Ajouter(sommet);
        }
        UnloadMesh(source);

        for (int x = 0; x < l; x++)
        for (int y = 0; y < h; y++)
            if (geometries[x, y] != null)
                blocs.Add((geometries[x, y].CreerMesh(), x, y));

        materiau = Geometrie.CreerMateriau(Psx.ShaderMap);
        Geometrie.ChangerTexture(ref materiau, MaterialMapIndex.Albedo, LoadTexture("./ressources/textures/Under.png"));
    }

    public static void Unload()
    {
        foreach ((Mesh mesh, _, _) in blocs) UnloadMesh(mesh);
        UnloadTexture(materiau.Maps[(int)MaterialMapIndex.Albedo].Texture);
    }

    /// <summary>Case vide devant un triangle</summary>
    private static (int, int) CaseDevant(Vector3 a, Vector3 b, Vector3 c, Vector3 normale)
    {
        Vector3 p = (a + b + c) / 3f + normale * 0.1f;
        return Map.Case(p.X, p.Z);
    }

    /// <summary>
    ///     Coupe un triangle en 4 (moins de déformation, lumière plus fine) et calcule sa lumière.
    ///     Renvoie null si le triangle est caché dans un mur
    /// </summary>
    private static Sommet[]? Decouper(Mesh source, int triangle)
    {
        Span<Sommet> s = stackalloc Sommet[3];
        for (int i = 0; i < 3; i++)
        {
            int v = triangle * 3 + i;
            s[i] = new Sommet(((Vector3*)source.Vertices)[v] + Map.MapPosition, ((Vector3*)source.Normals)[v], ((Vector2*)source.TexCoords)[v], Color.White);
        }

        (int x, int y) = CaseDevant(s[0].Position, s[1].Position, s[2].Position, s[0].Normale);
        if (Map.EstMur(x, y)) return null;
        Vector3 centre = Map.MapPosition + new Vector3(x, 0, y);

        Sommet Milieu(Sommet a, Sommet b) => a with { Position = (a.Position + b.Position) / 2f, Uv = (a.Uv + b.Uv) / 2f };
        Sommet Allumer(Sommet a)
        {
            // Point de test un peu vers le milieu de la case, pour ne pas être dans un mur voisin
            Vector3 decale = Vector3.Lerp(a.Position, new Vector3(centre.X, a.Position.Y, centre.Z), 0.12f);
            return a with { Couleur = Lumiere.VersCouleur(Lumiere.Eclairer(a.Position, a.Normale, decale)) };
        }

        Sommet s0 = Allumer(s[0]), s1 = Allumer(s[1]), s2 = Allumer(s[2]);
        Sommet ab = Allumer(Milieu(s[0], s[1])), bc = Allumer(Milieu(s[1], s[2])), ca = Allumer(Milieu(s[2], s[0]));
        return new[] { s0, ab, ca, ab, s1, bc, ca, bc, s2, ab, bc, ca };
    }

    /// <summary>
    ///     Lance des rayons sur le plan de la map pour trouver les cases visibles
    /// </summary>
    public static void ChercherVisibles(Camera3D camera, float proportions)
    {
        image++;
        Array.Clear(blocsVisibles);

        Vector3 regard = Vector3.Normalize(camera.Target - camera.Position);
        float champ = MathF.PI; // tout autour si on regarde très haut ou très bas
        if (MathF.Abs(regard.Y) < 0.5f)
        {
            // Plus on lève la tête, plus les coins de l'image voient sur les côtés
            float vertical = MathF.Tan(camera.FovY * MathF.PI / 360f);
            float devant = MathF.Sqrt(1 - regard.Y * regard.Y) - vertical * MathF.Abs(regard.Y);
            champ = devant > 0.05f ? Math.Min(MathF.Atan2(vertical * proportions, devant) + 0.12f, MathF.PI) : MathF.PI;
        }

        float milieu = MathF.Atan2(regard.X, regard.Z);
        for (int i = 0; i <= RAYONS; i++)
        {
            float angle = milieu + champ * (2f * i / RAYONS - 1);
            Rayon(camera.Position.X, camera.Position.Z, MathF.Sin(angle), MathF.Cos(angle));
        }

        // Toujours garder les cases autour du joueur
        (int cx, int cy) = Map.Case(camera.Position.X, camera.Position.Z);
        for (int x = cx - 1; x <= cx + 1; x++)
        for (int y = cy - 1; y <= cy + 1; y++)
            Voir(x, y);
    }

    /// <summary>Avance de case en case jusqu'au premier mur</summary>
    private static void Rayon(float x, float z, float dx, float dz)
    {
        float px = x - Map.MapPosition.X + 0.5f, pz = z - Map.MapPosition.Z + 0.5f;
        int cx = (int)MathF.Floor(px), cy = (int)MathF.Floor(pz);
        int sx = dx < 0 ? -1 : 1, sy = dz < 0 ? -1 : 1;
        float pasX = MathF.Abs(1f / dx), pasZ = MathF.Abs(1f / dz);
        float prochainX = (dx < 0 ? px - cx : cx + 1 - px) * pasX, prochainZ = (dz < 0 ? pz - cy : cy + 1 - pz) * pasZ;

        while (!Map.EstMur(cx, cy))
        {
            Voir(cx, cy);
            if (prochainX < prochainZ)
            {
                prochainX += pasX;
                cx += sx;
            }
            else
            {
                prochainZ += pasZ;
                cy += sy;
            }
        }
    }

    private static void Voir(int x, int y)
    {
        if ((uint)x >= (uint)Map.Largeur || (uint)y >= (uint)Map.Longueur) return;
        if (vuA[x, y] == image) return; // déjà vue par un autre rayon
        vuA[x, y] = image;

        // Marge d'une case : deux rayons peuvent passer de chaque côté d'un coin sans le voir
        int x1 = Math.Max(x - 1, 0) / TAILLE_BLOC, x2 = Math.Min(x + 1, Map.Largeur - 1) / TAILLE_BLOC;
        int y1 = Math.Max(y - 1, 0) / TAILLE_BLOC, y2 = Math.Min(y + 1, Map.Longueur - 1) / TAILLE_BLOC;
        blocsVisibles[x1, y1] = blocsVisibles[x1, y2] = blocsVisibles[x2, y1] = blocsVisibles[x2, y2] = true;
    }

    /// <summary>Vrai si une des cases sous cet objet est visible</summary>
    public static bool EstVisible(Vector3 position, float rayon)
    {
        (int x1, int y1) = Map.Case(position.X - rayon, position.Z - rayon);
        (int x2, int y2) = Map.Case(position.X + rayon, position.Z + rayon);
        for (int x = Math.Max(x1, 0); x <= Math.Min(x2, Map.Largeur - 1); x++)
        for (int y = Math.Max(y1, 0); y <= Math.Min(y2, Map.Longueur - 1); y++)
            if (vuA[x, y] == image)
                return true;
        return false;
    }

    public static void Dessiner()
    {
        foreach ((Mesh mesh, int x, int y) in blocs)
            if (blocsVisibles[x, y])
                DrawMesh(mesh, materiau, Matrix4x4.Identity);
    }
}
