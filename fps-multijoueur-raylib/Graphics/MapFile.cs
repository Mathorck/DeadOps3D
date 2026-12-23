namespace DeadOpsArcade3D.Graphics;

using DeadOpsArcade3D.Interfaces.Services;
using static Raylib_cs.Raylib;

/// <summary>The image that describes the map: a white pixel is a wall</summary>
public static class MapFile
{
    /// <summary>Path of the image</summary>
    public const string PATH = "./ressources/textures/Map.png";

    /// <summary>Reads the walls from the image</summary>
    public static bool[,] ReadWalls()
    {
        Image image = LoadImage(PATH);
        bool[,] walls = new bool[image.Width, image.Height];
        for (int x = 0; x < image.Width; x++)
        for (int y = 0; y < image.Height; y++)
            walls[x, y] = GetImageColor(image, x, y).R == 255;
        UnloadImage(image);
        return walls;
    }

    /// <summary>Draws the walls in an image, as in the file</summary>
    public static Image CreateImage(IMapService map)
    {
        Image image = GenImageColor(map.Width, map.Depth, Color.Black);
        for (int x = 0; x < map.Width; x++)
        for (int y = 0; y < map.Depth; y++)
            if (map.IsWall(x, y))
                ImageDrawPixel(ref image, x, y, Color.White);
        return image;
    }
}
