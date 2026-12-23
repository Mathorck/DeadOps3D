namespace DeadOpsArcade3D.Graphics;

using System.Numerics;
using DeadOpsArcade3D.Interfaces.Services;
using DeadOpsArcade3D.Models.Settings;
using DeadOpsArcade3D.Services.Gameplay;
using static Raylib_cs.Raylib;

/// <summary>
///     PlayStation 1 style rendering: 240p image, wobbly vertices, warped textures, 15-bit colours, fog
/// </summary>
public class Psx
{
    #region Settings

    /// <summary>Fog strength (0 = none, 0.06 = light, 0.15 = thick)</summary>
    private const float FOG_DENSITY = 0.075f;

    // Raylib cuts what is closer than 5 cm by default, and therefore the side of the weapon, which is held at 1 cm
    private const float NEAR = 0.01f, FAR = 1000f;

    /// <summary>Ground mist strength (0 = none, 1 = opaque)</summary>
    private const float GROUND_MIST = 0.4f;

    private static readonly Color _fogColor = new(30, 34, 48, 255);

    #endregion

    private readonly ISettingsService _settings;
    private readonly IMapService _map;

    /// <summary>Creates the rendering. The shaders are compiled by Load</summary>
    public Psx(ISettingsService settings, IMapService map)
    {
        _settings = settings;
        _map = map;
    }

    /// <summary>Shader of the map</summary>
    public Shader MapShader { get; private set; }

    /// <summary>Shader of the objects without animation</summary>
    public Shader ObjectShader { get; private set; }

    /// <summary>Shader of the animated characters</summary>
    public Shader CharacterShader { get; private set; }

    /// <summary>Shader of the first-person weapon</summary>
    public Shader WeaponShader { get; private set; }

    private static readonly string[] _uniformNames =
        { "cameraPos", "fogColor", "time", "density", "groundMist", "warp", "flash", "snapGrid", "mapArea" };

    // Shader + location of each uniform, looked up only once
    private (Shader Shader, int[] Loc)[] _shaders = Array.Empty<(Shader, int[])>();
    private Shader _screenShader;
    private int _locResolution, _locPs1Colors;
    private RenderTexture2D _target;

    /// <summary>Strength of the light from the last shot (1 then 0)</summary>
    public float MuzzleLight { get; private set; }

    #region Shaders

    // A browser uses OpenGL ES: the same language, but the precision must be given
    private static string Header => OperatingSystem.IsBrowser()
        ? "#version 300 es\nprecision highp float;\nprecision highp int;\nprecision highp sampler2D;\n"
        : "#version 330\n";

    private const string VERTEX = @"
in vec3 vertexPosition;
in vec2 vertexTexCoord;
in vec3 vertexNormal;
in vec4 vertexColor;
uniform mat4 mvp;
uniform mat4 matModel;
uniform sampler2D texture1;
uniform vec4 mapArea;      // origin and size of the map
uniform vec2 snapGrid;       // grid the vertices are rounded to
uniform vec3 cameraPos;
uniform float flash;
#ifdef BONES
// Animation computed by the graphics card
in vec4 vertexTangent;      // weights of the 4 bones
in vec2 vertexTexCoord2;    // numbers of the 4 bones, packed two by two
uniform vec4 bones[144];       // 3 matrix rows per bone
#endif
out vec3 fragPosition;
out vec2 uvNormal;
out vec3 uvPsx;         // uv * w and w: gives the PS1 warping without glitches near the camera
out vec4 fragColor;
out vec3 light;
void main()
{
    vec4 vertex = vec4(vertexPosition, 1.0);
    vec3 normal = vertexNormal;
#ifdef BONES
    ivec4 id = ivec4(mod(vertexTexCoord2.x, 256.0), floor(vertexTexCoord2.x / 256.0), mod(vertexTexCoord2.y, 256.0), floor(vertexTexCoord2.y / 256.0)) * 3;
    vec4 l0 = vec4(0.0), l1 = vec4(0.0), l2 = vec4(0.0);
    for (int i = 0; i < 4; i++)
    {
        l0 += bones[id[i]] * vertexTangent[i];
        l1 += bones[id[i] + 1] * vertexTangent[i];
        l2 += bones[id[i] + 2] * vertexTangent[i];
    }
    vertex = vec4(dot(l0, vertex), dot(l1, vertex), dot(l2, vertex), 1.0);
    normal = vec3(dot(l0.xyz, normal), dot(l1.xyz, normal), dot(l2.xyz, normal));
#endif
#ifdef WEAPON
    gl_Position = mvp * vertex;
    fragPosition = cameraPos;
    uvNormal = vertexTexCoord;
    uvPsx = vec3(vertexTexCoord, 1.0);
    fragColor = vertexColor;
    light = vec3(1.0);
    return;
#endif
    fragPosition = vec3(matModel * vertex);
    vec3 n = normalize(mat3(matModel) * normal);
#ifdef MAP
    light = vertexColor.rgb * 2.0;
    fragColor = vec4(1.0);
#else
    light = textureLod(texture1, (fragPosition.xz - mapArea.xy) / mapArea.zw, 0.0).rgb * 2.0 * (0.85 + 0.25 * n.y);
    fragColor = vertexColor;
#endif
    vec3 v = cameraPos - fragPosition;
    float d = length(v);
    light += vec3(1.5, 0.95, 0.45) * flash * exp(-d * 0.45) * (0.4 + 0.6 * max(dot(n, v / max(d, 0.001)), 0.0));

    vec4 p = mvp * vertex;
    if (p.w > 0.0) p.xy = floor(p.xy / p.w * snapGrid + 0.5) / snapGrid * p.w;
    gl_Position = p;
    uvNormal = vertexTexCoord;
    float w = max(p.w, 0.3);
    uvPsx = vec3(vertexTexCoord * w, w);
}";

    private const string FRAGMENT = @"
in vec3 fragPosition;
in vec2 uvNormal;
in vec3 uvPsx;
in vec4 fragColor;
in vec3 light;
uniform sampler2D texture0;
uniform vec4 colDiffuse;
uniform vec3 cameraPos;
uniform float time;
uniform float density;
uniform float groundMist;
uniform float warp;
uniform vec3 fogColor;
out vec4 finalColor;

float hash(vec2 p) { p = fract(p * vec2(123.34, 456.21)); p += dot(p, p + 45.32); return fract(p.x * p.y); }
float noise(vec2 x)
{
    vec2 i = floor(x), f = fract(x);
    f = f * f * (3.0 - 2.0 * f);
    return mix(mix(hash(i), hash(i + vec2(1, 0)), f.x), mix(hash(i + vec2(0, 1)), hash(i + vec2(1, 1)), f.x), f.y);
}

void main()
{
#ifdef WEAPON
    finalColor = texture(texture0, uvNormal) * colDiffuse * fragColor;
    return;
#endif
    float dist = length(fragPosition - cameraPos);
    // Less warping up close, otherwise walls become unreadable
    float strength = warp * smoothstep(0.4, 2.2, dist);
    vec4 base = texture(texture0, mix(uvNormal, uvPsx.xy / uvPsx.z, strength)) * colDiffuse * fragColor;
    if (base.a < 0.1) discard;
    float fog = 1.0 - exp(-dist * density);
    vec2 p = fragPosition.xz * 1.6 + vec2(time * 0.22, time * 0.13);
    float mist = groundMist * (1.0 - smoothstep(0.0, 0.5, fragPosition.y)) * smoothstep(0.25, 0.75, noise(p) * 0.65 + noise(p * 2.3) * 0.35) * smoothstep(0.5, 4.0, dist);
    float total = min(1.0 - (1.0 - fog) * (1.0 - mist), 0.88);
    // The fog picks up a little of the LED colours
    finalColor = vec4(mix(base.rgb * light, fogColor + light * 0.13, total), base.a);
}";

    private const string SCREEN_VERTEX = @"
in vec3 vertexPosition;
in vec2 vertexTexCoord;
uniform mat4 mvp;
out vec2 fragTexCoord;
void main()
{
    fragTexCoord = vertexTexCoord;
    gl_Position = mvp * vec4(vertexPosition, 1.0);
}";

    private const string SCREEN = @"
in vec2 fragTexCoord;
uniform sampler2D texture0;
uniform vec2 resolution;
uniform float ps1Colors;
out vec4 finalColor;
const float bayer[16] = float[](0., 8., 2., 10., 12., 4., 14., 6., 3., 11., 1., 9., 15., 7., 13., 5.);
void main()
{
    ivec2 p = ivec2(fragTexCoord * resolution);
    vec3 c = texelFetch(texture0, p, 0).rgb;
    if (ps1Colors < 0.5) { finalColor = vec4(c, 1.0); return; }
    float threshold = (bayer[(p.y & 3) * 4 + (p.x & 3)] + 0.5) / 16.0;
    finalColor = vec4(floor(clamp(c, 0.0, 1.0) * 31.0 + threshold) / 31.0, 1.0); // 5 bits per colour
}";

    #endregion

    #region Sys

    /// <summary>Call after InitWindow and before loading the models</summary>
    public void Load()
    {
        Rlgl.SetClipPlanes(NEAR, FAR);
        MapShader = Compile("#define MAP\n");
        ObjectShader = Compile("");
        CharacterShader = Compile("#define BONES\n");
        WeaponShader = Compile("#define BONES\n#define WEAPON\n");
        _shaders = new[] { MapShader, ObjectShader, CharacterShader }
            .Select(shader => (shader, _uniformNames.Select(name => GetShaderLocation(shader, name)).ToArray())).ToArray();

        _screenShader = LoadShaderFromMemory(Header + SCREEN_VERTEX, Header + SCREEN);
        _locResolution = GetShaderLocation(_screenShader, "resolution");
        _locPs1Colors = GetShaderLocation(_screenShader, "ps1Colors");
    }

    private static Shader Compile(string options)
    {
        return LoadShaderFromMemory(Header + options + VERTEX, Header + options + FRAGMENT);
    }

    /// <summary>Frees the shaders</summary>
    public void Unload()
    {
        UnloadRenderTexture(_target);
        UnloadShader(MapShader);
        UnloadShader(ObjectShader);
        UnloadShader(CharacterShader);
        UnloadShader(WeaponShader);
        UnloadShader(_screenShader);
    }

    /// <summary>A shot lights up the walls around the player</summary>
    public void Flash()
    {
        MuzzleLight = 1f;
    }

    /// <summary>Starts the 3D image, call before BeginMode3D</summary>
    public void Begin(Camera3D camera)
    {
        GameSettings settings = _settings.Current;
        int screenHeight = Math.Max(1, GetScreenHeight());
        // No need to draw more pixels than the screen can show
        int height = settings.RenderHeight == GameSettings.SCREEN ? screenHeight : Math.Min(settings.RenderHeight, screenHeight);
        int width = Math.Max(1, height * GetScreenWidth() / screenHeight);
        if (_target.Texture.Width != width || _target.Texture.Height != height)
        {
            if (_target.Id != 0) UnloadRenderTexture(_target);
            _target = LoadRenderTexture(width, height);
        }

        MuzzleLight *= MathF.Exp(-GetFrameTime() * 16f);
        float time = (float)GetTime();
        Vector3 fogColor = new Vector3(_fogColor.R, _fogColor.G, _fogColor.B) / 255f;
        Vector4 mapArea = new(MapService.Origin.X - 0.5f, MapService.Origin.Z - 0.5f, Math.Max(1, _map.Width), Math.Max(1, _map.Depth));
        foreach ((Shader shader, int[] loc) in _shaders)
        {
            SetShaderValue(shader, loc[0], camera.Position, ShaderUniformDataType.Vec3);
            SetShaderValue(shader, loc[1], fogColor, ShaderUniformDataType.Vec3);
            SetShaderValue(shader, loc[2], time, ShaderUniformDataType.Float);
            SetShaderValue(shader, loc[3], FOG_DENSITY, ShaderUniformDataType.Float);
            SetShaderValue(shader, loc[4], settings.GroundMist ? GROUND_MIST : 0f, ShaderUniformDataType.Float);
            SetShaderValue(shader, loc[5], settings.Warp, ShaderUniformDataType.Float);
            SetShaderValue(shader, loc[6], MuzzleLight, ShaderUniformDataType.Float);
            SetShaderValue(shader, loc[7], new Vector2(width, height) / 2f, ShaderUniformDataType.Vec2);
            SetShaderValue(shader, loc[8], mapArea, ShaderUniformDataType.Vec4);
        }

        BeginTextureMode(_target);
        ClearBackground(_fogColor);
    }

    /// <summary>Draws the 3D image scaled up to the screen, call before the GUI</summary>
    public void End()
    {
        EndTextureMode();
        SetShaderValue(_screenShader, _locResolution, new Vector2(_target.Texture.Width, _target.Texture.Height), ShaderUniformDataType.Vec2);
        SetShaderValue(_screenShader, _locPs1Colors, _settings.Current.Ps1Colors ? 1f : 0f, ShaderUniformDataType.Float);
        BeginShaderMode(_screenShader);
        DrawTexturePro(_target.Texture,
            new Rectangle(0, 0, _target.Texture.Width, -_target.Texture.Height), // a RenderTexture is upside down
            new Rectangle(0, 0, GetScreenWidth(), GetScreenHeight()), Vector2.Zero, 0, Color.White);
        EndShaderMode();
    }

    #endregion
}
