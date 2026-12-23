namespace DeadOpsArcade3D.Renderables;

using System.Numerics;
using DeadOpsArcade3D.Graphics;
using DeadOpsArcade3D.Interfaces;
using DeadOpsArcade3D.Interfaces.Services;
using DeadOpsArcade3D.Models.Entities;
using DeadOpsArcade3D.Models.Enums;
using DeadOpsArcade3D.Renderables.World;
using DeadOpsArcade3D.Services.Gameplay;
using static Raylib_cs.Raylib;

/// <summary>
///     The background of the launcher: a small room made with the walls, the LEDs and the fog of the game,
///     where the character of the player is waiting
/// </summary>
public class LauncherScene
{
    private const float ANIM_FPS = 60f; // Raylib samples glTF animations 60 times per second
    private const float FIELD_OF_VIEW = 35f;
    private const float EYE_HEIGHT = 0.42f, LOOK_HEIGHT = 0.36f;
    private const float FAR = 1.75f, NEAR = 1.45f; // distance of the camera
    private const float LIFT = 0.06f; // leaves space for the name under the character when the camera is near
    private const float CAMERA_SPEED = 7f;

    private static readonly Color _characterLight = new(185, 180, 195, 255);

    // Seen from above. The camera is at the bottom and looks up, the character is at @
    private static readonly string[] _room =
    {
        "###############",
        "####.......####",
        "##...........##",
        "##..#.....#..##",
        "#.............#",
        "#..#.......#..#",
        "#......@......#",
        "#.............#",
        "##...........##",
        "###############"
    };

    private readonly ISettingsService _settings;
    private readonly MapService _map = new();
    private readonly Psx _psx;
    private readonly Lighting _lighting;
    private readonly Visibility _visibility;
    private readonly IRenderable[] _world;
    private readonly CharacterModels _models;
    private Texture2D _light;
    private Vector3 _feet;
    private float _greetingTime;

    // Where the character is on the screen (-1 to 1) and distance of the camera, null before the first frame
    private Vector2? _view;

    /// <summary>Creates the scene. Nothing is loaded before Load</summary>
    /// <param name="settings">Character of the player, and quality of the image</param>
    public LauncherScene(ISettingsService settings)
    {
        _settings = settings;
        _psx = new Psx(settings, _map);
        _lighting = new Lighting(_map, _psx);
        _visibility = new Visibility(_map);
        _models = new CharacterModels(_psx);
        _world = new IRenderable[] { new MapRenderable(_map, _psx, _lighting, _visibility), new LedRenderable(_psx, _lighting) };
    }

    /// <summary>Loads the room and the characters. The window must be open</summary>
    public void Load()
    {
        bool[,] walls = new bool[_room[0].Length, _room.Length];
        for (int x = 0; x < _room[0].Length; x++)
        for (int y = 0; y < _room.Length; y++)
        {
            walls[x, y] = _room[y][x] == '#';
            if (_room[y][x] == '@') _feet = MapService.Origin + new Vector3(x, 0, y);
        }
        _map.Load(walls);

        _psx.Load();
        _lighting.Load();
        _visibility.Load();
        foreach (IRenderable renderable in _world) renderable.Load();
        
        // The character is lit from the front, otherwise its face would be too dark
        Image image = GenImageColor(1, 1, _characterLight);
        _light = LoadTextureFromImage(image);
        UnloadImage(image);
        _models.Load(_light);
        Greet();
    }

    /// <summary>The character waves, for example after a change of skin</summary>
    public void Greet()
    {
        _greetingTime = 0;
    }

    /// <summary>Draws the scene over the whole window, call between BeginDrawing and EndDrawing</summary>
    /// <param name="area">Part of the window in which the character stands</param>
    /// <param name="isClose">True to look at the character from closer</param>
    public void Draw(Rectangle area, bool isClose)
    {
        _greetingTime += GetFrameTime();
        float aspectRatio = GetScreenWidth() / (float)Math.Max(1, GetScreenHeight());
        Camera3D camera = MoveCamera(area, isClose, aspectRatio);
        _visibility.Update(camera, aspectRatio);

        PlayerSkin skin = _settings.Current.Skin;
        int frame = (int)(_greetingTime * ANIM_FPS);
        bool isWaving = frame < _models.GetFrameCount(skin, AnimationState.Wave);

        _psx.Begin(camera);
        BeginMode3D(camera);
        foreach (IRenderable renderable in _world) renderable.Draw(new Frame(1, camera));
        Vector3 toCamera = camera.Position - _feet;
        _models.Draw(skin, isWaving ? AnimationState.Wave : AnimationState.Idle, frame, _feet, MathF.Atan2(toCamera.X, toCamera.Z));
        EndMode3D();
        _psx.End();
    }

    /// <summary>Frees everything</summary>
    public void Unload()
    {
        foreach (IRenderable renderable in _world) renderable.Unload();
        _models.Unload();
        UnloadTexture(_light);
        _lighting.Unload();
        _psx.Unload();
    }

    /// <summary>Slides towards the view of the current page</summary>
    private Camera3D MoveCamera(Rectangle area, bool isClose, float aspectRatio)
    {
        Vector2 wanted = new((area.X + area.Width / 2) / Math.Max(1, GetScreenWidth()) * 2 - 1, isClose ? NEAR : FAR);
        Vector2 view = Vector2.Lerp(_view ?? wanted, wanted, 1 - MathF.Exp(-GetFrameTime() * CAMERA_SPEED));
        _view = view;

        // Moves the camera to the side instead of turning it, so the character is never deformed
        float side = view.X * view.Y * aspectRatio * MathF.Tan(FIELD_OF_VIEW * MathF.PI / 360f);
        float lift = LIFT * (FAR - view.Y) / (FAR - NEAR);
        Vector3 eye = _feet + new Vector3(-side, EYE_HEIGHT - lift, view.Y);
        return new Camera3D(eye, eye + new Vector3(0, LOOK_HEIGHT - EYE_HEIGHT, -view.Y), Vector3.UnitY, FIELD_OF_VIEW, CameraProjection.Perspective);
    }
}
