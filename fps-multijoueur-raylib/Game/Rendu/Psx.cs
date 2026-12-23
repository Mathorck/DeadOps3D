using System.Numerics;
using static Raylib_cs.Raylib;

namespace DeadOpsArcade3D.Game;

/// <summary>
///     Rendu façon PlayStation 1 : image en 240p, sommets qui tremblent, textures déformées, couleurs 15 bits, brouillard
/// </summary>
public static class Psx
{
    #region Réglages

    /// <summary>Hauteur de l'image 3D en pixels (240 = PS1)</summary>
    public const int HAUTEUR = 240;

    /// <summary>Déformation des textures (0 = aucune, 1 = PS1)</summary>
    public static float Deformation = 0.6f;

    /// <summary>Force du brouillard (0 = aucun, 0.06 = léger, 0.15 = épais)</summary>
    public static float Densite = 0.075f;

    /// <summary>Force de la brume au sol (0 = aucune, 1 = opaque)</summary>
    public static float BrumeSol = 0.4f;

    public static Color Couleur = new(30, 34, 48, 255);

    #endregion

    /// <summary>Shaders : décor, objets simples, personnages animés, arme en vue à la première personne</summary>
    public static Shader ShaderMap, ShaderObjet, ShaderPerso, ShaderArme;

    private static readonly string[] nomsUniformes =
        { "cameraPos", "couleur", "temps", "densite", "brume", "deformation", "flash", "pas", "zone" };

    // Shader + emplacement de chaque uniforme, cherchés une seule fois
    private static (Shader Shader, int[] Loc)[] shaders = Array.Empty<(Shader, int[])>();
    private static Shader shaderEcran;
    private static int locResolution;
    private static RenderTexture2D cible;

    /// <summary>Force de la lumière du dernier tir (1 puis 0)</summary>
    public static float LumiereTir { get; private set; }

    #region Shaders

    private const string VERTEX = @"
in vec3 vertexPosition;
in vec2 vertexTexCoord;
in vec3 vertexNormal;
in vec4 vertexColor;
uniform mat4 mvp;
uniform mat4 matModel;
uniform sampler2D texture1;
uniform vec4 zone;      // origine et taille de la map
uniform vec2 pas;       // grille sur laquelle les sommets sont arrondis
uniform vec3 cameraPos;
uniform float flash;
#ifdef OS
// Animation calculée par la carte graphique
in vec4 vertexTangent;      // poids des 4 os
in vec2 vertexTexCoord2;    // numéros des 4 os, rangés deux par deux
uniform vec4 os[144];       // 3 lignes de matrice par os
#endif
out vec3 fragPosition;
out vec2 uvNormal;
out vec3 uvPsx;         // uv * w et w : donne la déformation PS1 sans bug près de la caméra
out vec4 fragColor;
out vec3 lumiere;
void main()
{
    vec4 sommet = vec4(vertexPosition, 1.0);
    vec3 normale = vertexNormal;
#ifdef OS
    ivec4 id = ivec4(mod(vertexTexCoord2.x, 256.0), floor(vertexTexCoord2.x / 256.0), mod(vertexTexCoord2.y, 256.0), floor(vertexTexCoord2.y / 256.0)) * 3;
    vec4 l0 = vec4(0.0), l1 = vec4(0.0), l2 = vec4(0.0);
    for (int i = 0; i < 4; i++)
    {
        l0 += os[id[i]] * vertexTangent[i];
        l1 += os[id[i] + 1] * vertexTangent[i];
        l2 += os[id[i] + 2] * vertexTangent[i];
    }
    sommet = vec4(dot(l0, sommet), dot(l1, sommet), dot(l2, sommet), 1.0);
    normale = vec3(dot(l0.xyz, normale), dot(l1.xyz, normale), dot(l2.xyz, normale));
#endif
#ifdef ARME
    gl_Position = mvp * sommet;
    fragPosition = cameraPos;
    uvNormal = vertexTexCoord;
    uvPsx = vec3(vertexTexCoord, 1.0);
    fragColor = vertexColor;
    lumiere = vec3(1.0);
    return;
#endif
    fragPosition = vec3(matModel * sommet);
    vec3 n = normalize(mat3(matModel) * normale);
#ifdef MAP
    lumiere = vertexColor.rgb * 2.0;
    fragColor = vec4(1.0);
#else
    lumiere = textureLod(texture1, (fragPosition.xz - zone.xy) / zone.zw, 0.0).rgb * 2.0 * (0.85 + 0.25 * n.y);
    fragColor = vertexColor;
#endif
    vec3 v = cameraPos - fragPosition;
    float d = length(v);
    lumiere += vec3(1.5, 0.95, 0.45) * flash * exp(-d * 0.45) * (0.4 + 0.6 * max(dot(n, v / max(d, 0.001)), 0.0));

    vec4 p = mvp * sommet;
    if (p.w > 0.0) p.xy = floor(p.xy / p.w * pas + 0.5) / pas * p.w;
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
in vec3 lumiere;
uniform sampler2D texture0;
uniform vec4 colDiffuse;
uniform vec3 cameraPos;
uniform float temps;
uniform float densite;
uniform float brume;
uniform float deformation;
uniform vec3 couleur;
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
#ifdef ARME
    finalColor = texture(texture0, uvNormal) * colDiffuse * fragColor;
    return;
#endif
    float dist = length(fragPosition - cameraPos);
    // Moins de déformation de très près, sinon les murs deviennent illisibles
    float force = deformation * smoothstep(0.4, 2.2, dist);
    vec4 base = texture(texture0, mix(uvNormal, uvPsx.xy / uvPsx.z, force)) * colDiffuse * fragColor;
    if (base.a < 0.1) discard;
    float fog = 1.0 - exp(-dist * densite);
    vec2 p = fragPosition.xz * 1.6 + vec2(temps * 0.22, temps * 0.13);
    float mist = brume * (1.0 - smoothstep(0.0, 0.5, fragPosition.y)) * smoothstep(0.25, 0.75, noise(p) * 0.65 + noise(p * 2.3) * 0.35) * smoothstep(0.5, 4.0, dist);
    float total = min(1.0 - (1.0 - fog) * (1.0 - mist), 0.88);
    // Le brouillard prend un peu la couleur des LED
    finalColor = vec4(mix(base.rgb * lumiere, couleur + lumiere * 0.13, total), base.a);
}";

    private const string ECRAN = @"#version 330
in vec2 fragTexCoord;
uniform sampler2D texture0;
uniform vec2 resolution;
out vec4 finalColor;
const float bayer[16] = float[](0., 8., 2., 10., 12., 4., 14., 6., 3., 11., 1., 9., 15., 7., 13., 5.);
void main()
{
    ivec2 p = ivec2(fragTexCoord * resolution);
    vec3 c = texelFetch(texture0, p, 0).rgb;
    float seuil = (bayer[(p.y & 3) * 4 + (p.x & 3)] + 0.5) / 16.0;
    finalColor = vec4(floor(clamp(c, 0.0, 1.0) * 31.0 + seuil) / 31.0, 1.0); // 5 bits par couleur
}";

    #endregion

    #region Sys

    /// <summary>À appeler après InitWindow et avant de charger les modèles</summary>
    public static void Init()
    {
        ShaderMap = Compiler("#define MAP\n");
        ShaderObjet = Compiler("");
        ShaderPerso = Compiler("#define OS\n");
        ShaderArme = Compiler("#define OS\n#define ARME\n");
        shaders = new[] { ShaderMap, ShaderObjet, ShaderPerso }
            .Select(shader => (shader, nomsUniformes.Select(nom => GetShaderLocation(shader, nom)).ToArray())).ToArray();

        shaderEcran = LoadShaderFromMemory(null!, ECRAN);
        locResolution = GetShaderLocation(shaderEcran, "resolution");
    }

    private static Shader Compiler(string options)
    {
        return LoadShaderFromMemory("#version 330\n" + options + VERTEX, "#version 330\n" + options + FRAGMENT);
    }

    public static void Unload()
    {
        UnloadRenderTexture(cible);
        UnloadShader(ShaderMap);
        UnloadShader(ShaderObjet);
        UnloadShader(ShaderPerso);
        UnloadShader(ShaderArme);
        UnloadShader(shaderEcran);
    }

    /// <summary>Un tir éclaire les murs autour du joueur</summary>
    public static void Flash()
    {
        LumiereTir = 1f;
    }

    /// <summary>Commence l'image 3D, à appeler avant BeginMode3D</summary>
    public static void Debut(Camera3D camera)
    {
        int l = Math.Max(1, HAUTEUR * GetScreenWidth() / Math.Max(1, GetScreenHeight()));
        if (cible.Texture.Width != l)
        {
            if (cible.Id != 0) UnloadRenderTexture(cible);
            cible = LoadRenderTexture(l, HAUTEUR);
        }

        LumiereTir *= MathF.Exp(-GetFrameTime() * 16f);
        float temps = (float)GetTime();
        Vector3 couleur = new Vector3(Couleur.R, Couleur.G, Couleur.B) / 255f;
        Vector4 zone = new(Map.MapPosition.X - 0.5f, Map.MapPosition.Z - 0.5f, Map.Largeur, Map.Longueur);
        foreach ((Shader shader, int[] loc) in shaders)
        {
            SetShaderValue(shader, loc[0], camera.Position, ShaderUniformDataType.Vec3);
            SetShaderValue(shader, loc[1], couleur, ShaderUniformDataType.Vec3);
            SetShaderValue(shader, loc[2], temps, ShaderUniformDataType.Float);
            SetShaderValue(shader, loc[3], Densite, ShaderUniformDataType.Float);
            SetShaderValue(shader, loc[4], BrumeSol, ShaderUniformDataType.Float);
            SetShaderValue(shader, loc[5], Deformation, ShaderUniformDataType.Float);
            SetShaderValue(shader, loc[6], LumiereTir, ShaderUniformDataType.Float);
            SetShaderValue(shader, loc[7], new Vector2(l, HAUTEUR) / 2f, ShaderUniformDataType.Vec2);
            SetShaderValue(shader, loc[8], zone, ShaderUniformDataType.Vec4);
        }

        BeginTextureMode(cible);
        ClearBackground(Couleur);
    }

    /// <summary>Affiche l'image 3D agrandie à l'écran, à appeler avant le GUI</summary>
    public static void Fin()
    {
        EndTextureMode();
        SetShaderValue(shaderEcran, locResolution, new Vector2(cible.Texture.Width, HAUTEUR), ShaderUniformDataType.Vec2);
        BeginShaderMode(shaderEcran);
        DrawTexturePro(cible.Texture,
            new Rectangle(0, 0, cible.Texture.Width, -HAUTEUR), // une RenderTexture est à l'envers
            new Rectangle(0, 0, GetScreenWidth(), GetScreenHeight()), Vector2.Zero, 0, Color.White);
        EndShaderMode();
    }

    #endregion
}
