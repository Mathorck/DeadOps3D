using System.Numerics;

namespace DeadOpsArcade3D.Game;

/// <summary>
///     Les murs de la map (logique). L'affichage est dans MapRendu
/// </summary>
public static class Map
{
    public static readonly Vector3 MapPosition = new(-16.0f, 0.0f, -8.0f);

    private static bool[,] murs = new bool[0, 0];

    public static int Largeur => murs.GetLength(0);
    public static int Longueur => murs.GetLength(1);

    public static void Init(bool[,] nouveauxMurs)
    {
        murs = nouveauxMurs;
    }

    /// <summary>Numéro de la case à cette position</summary>
    public static (int X, int Y) Case(float x, float z)
    {
        return ((int)MathF.Floor(x - MapPosition.X + 0.5f), (int)MathF.Floor(z - MapPosition.Z + 0.5f));
    }

    /// <summary>Vrai si la case est un mur. En dehors de la map, tout est un mur</summary>
    public static bool EstMur(int x, int y)
    {
        return (uint)x >= (uint)Largeur || (uint)y >= (uint)Longueur || murs[x, y];
    }

    public static bool EstMur(float x, float z)
    {
        (int cx, int cy) = Case(x, z);
        return EstMur(cx, cy);
    }

    /// <summary>
    ///     Vrai si un rectangle touche un mur. Ne regarde que les cases sous le rectangle, pas toute la map
    /// </summary>
    public static bool ToucheMur(float x, float z, float demiX, float demiZ)
    {
        (int x1, int y1) = Case(x - demiX, z - demiZ);
        (int x2, int y2) = Case(x + demiX, z + demiZ);
        for (int cy = y1; cy <= y2; cy++)
        for (int cx = x1; cx <= x2; cx++)
            if (EstMur(cx, cy))
                return true;
        return false;
    }
}
