using System.Numerics;
using static Raylib_cs.Raylib;

namespace DeadOpsArcade3D.Game;

/// <summary>
///     Rendu façon PlayStation 1 : image en 240p, sommets qui tremblent, textures déformées, couleurs 15 bits,
///     brouillard, et lumière de LED calculée une seule fois au chargement de la map
/// </summary>
public static unsafe class Psx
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

    private record struct Led(Vector3 Position, Vector3 Normale, Vector3 Couleur);

    private static readonly List<Led> leds = new();
    private static bool[,] murs = new bool[0, 0];
    private static Vector3[,] grille = new Vector3[0, 0];
    private static int largeur, longueur;

    private static Shader shaderMap, shaderObjet, shaderEcran;
    private static Texture2D textureLumiere;
    private static RenderTexture2D cible;
    private static Model modeleLed;
    private static float flash;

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
out vec3 fragPosition;
out vec2 uvNormal;
out vec3 uvPsx;         // uv * w et w : donne la déformation PS1 sans bug près de la caméra
out vec4 fragColor;
out vec3 lumiere;
void main()
{
    fragPosition = vec3(matModel * vec4(vertexPosition, 1.0));
    vec3 n = normalize(mat3(matModel) * vertexNormal);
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

    vec4 p = mvp * vec4(vertexPosition, 1.0);
    if (p.w > 0.0) p.xy = floor(p.xy / p.w * pas + 0.5) / pas * p.w;
    gl_Position = p;
    uvNormal = vertexTexCoord;
    float w = max(p.w, 0.3);
    uvPsx = vec3(vertexTexCoord * w, w);
}";

    private const string FRAGMENT = @"#version 330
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
        shaderMap = LoadShaderFromMemory("#version 330\n#define MAP\n" + VERTEX, FRAGMENT);
        shaderObjet = LoadShaderFromMemory("#version 330\n" + VERTEX, FRAGMENT);
        shaderEcran = LoadShaderFromMemory(null!, ECRAN);

        Image image = LoadImage("./ressources/textures/Map.png");
        largeur = image.Width;
        longueur = image.Height;
        murs = new bool[largeur, longueur];
        for (int x = 0; x < largeur; x++)
        for (int y = 0; y < longueur; y++)
            murs[x, y] = GetImageColor(image, x, y).R > 127;
        UnloadImage(image);

        PlacerLeds();
        CalculerGrille();
        modeleLed = CreerModeleLed();
    }

    public static void Unload()
    {
        UnloadModel(modeleLed);
        UnloadTexture(textureLumiere);
        UnloadRenderTexture(cible);
        UnloadShader(shaderMap);
        UnloadShader(shaderObjet);
        UnloadShader(shaderEcran);
    }

    /// <summary>Applique le rendu à un modèle (une seule fois, après son chargement)</summary>
    public static void Appliquer(Model model)
    {
        for (int i = 0; i < model.MaterialCount; i++)
        {
            model.Materials[i].Shader = shaderObjet;
            model.Materials[i].Maps[(int)MaterialMapIndex.Metalness].Texture = textureLumiere; // = texture1 dans le shader
        }
    }

    /// <summary>Remplace BeginDrawing/ClearBackground pour la partie 3D : à appeler avant BeginMode3D</summary>
    public static void Debut(Camera3D camera)
    {
        int l = Math.Max(1, HAUTEUR * GetScreenWidth() / Math.Max(1, GetScreenHeight()));
        if (cible.Texture.Width != l)
        {
            if (cible.Id != 0) UnloadRenderTexture(cible);
            cible = LoadRenderTexture(l, HAUTEUR);
        }

        flash *= MathF.Exp(-GetFrameTime() * 16f);
        foreach (Shader shader in new[] { shaderMap, shaderObjet })
        {
            Uniforme(shader, "cameraPos", camera.Position, ShaderUniformDataType.Vec3);
            Uniforme(shader, "couleur", new Vector3(Couleur.R, Couleur.G, Couleur.B) / 255f, ShaderUniformDataType.Vec3);
            Uniforme(shader, "temps", (float)GetTime(), ShaderUniformDataType.Float);
            Uniforme(shader, "densite", Densite, ShaderUniformDataType.Float);
            Uniforme(shader, "brume", BrumeSol, ShaderUniformDataType.Float);
            Uniforme(shader, "deformation", Deformation, ShaderUniformDataType.Float);
            Uniforme(shader, "flash", flash, ShaderUniformDataType.Float);
            Uniforme(shader, "pas", new Vector2(l, HAUTEUR) / 2f, ShaderUniformDataType.Vec2);
            Uniforme(shader, "zone", new Vector4(Map.MapPosition.X - 0.5f, Map.MapPosition.Z - 0.5f, largeur, longueur), ShaderUniformDataType.Vec4);
        }

        BeginTextureMode(cible);
        ClearBackground(Couleur);
    }

    /// <summary>Dessine les LED, à appeler entre BeginMode3D et EndMode3D</summary>
    public static void DessinerLeds()
    {
        DrawModel(modeleLed, Vector3.Zero, 1f, Color.White);
    }

    /// <summary>Affiche l'image 3D agrandie à l'écran, à appeler avant le GUI</summary>
    public static void Fin()
    {
        EndTextureMode();
        Uniforme(shaderEcran, "resolution", new Vector2(cible.Texture.Width, HAUTEUR), ShaderUniformDataType.Vec2);
        BeginShaderMode(shaderEcran);
        DrawTexturePro(cible.Texture,
            new Rectangle(0, 0, cible.Texture.Width, -HAUTEUR), // une RenderTexture est à l'envers
            new Rectangle(0, 0, GetScreenWidth(), GetScreenHeight()), Vector2.Zero, 0, Color.White);
        EndShaderMode();
    }

    private static void Uniforme<T>(Shader shader, string nom, T valeur, ShaderUniformDataType type) where T : unmanaged
    {
        SetShaderValue(shader, GetShaderLocation(shader, nom), valeur, type);
    }

    #endregion

    #region Lumière

    /// <summary>Un tir éclaire les murs autour du joueur</summary>
    public static void Flash()
    {
        flash = 1f;
    }

    /// <summary>Couleur à donner à l'arme selon la lumière à cet endroit</summary>
    public static Color Teinte(Vector3 position)
    {
        int x = Math.Clamp((int)((position.X - Map.MapPosition.X + 0.5f) * PAR_CASE), 0, largeur * PAR_CASE - 1);
        int y = Math.Clamp((int)((position.Z - Map.MapPosition.Z + 0.5f) * PAR_CASE), 0, longueur * PAR_CASE - 1);
        Vector3 l = Vector3.Clamp(grille[x, y] * 0.6f + new Vector3(0.3f) + new Vector3(1f, 0.8f, 0.5f) * flash, Vector3.Zero, Vector3.One);
        return new Color((byte)(l.X * 255), (byte)(l.Y * 255), (byte)(l.Z * 255), (byte)255);
    }

    private static bool EstMur(float x, float z)
    {
        int cx = (int)MathF.Floor(x - Map.MapPosition.X + 0.5f), cy = (int)MathF.Floor(z - Map.MapPosition.Z + 0.5f);
        return cx < 0 || cy < 0 || cx >= largeur || cy >= longueur || murs[cx, cy];
    }

    /// <summary>Pose des LED sur les murs, assez loin les unes des autres. Toujours aux mêmes endroits</summary>
    private static void PlacerLeds()
    {
        leds.Clear();
        List<(Vector3 Position, Vector3 Normale)> places = new();
        for (int x = 1; x < largeur - 1; x++)
        for (int y = 1; y < longueur - 1; y++)
        {
            if (murs[x, y]) continue;
            foreach ((int dx, int dy) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
                if (murs[x + dx, y + dy])
                    places.Add((Map.MapPosition + new Vector3(x + dx * 0.47f, 0.80f, y + dy * 0.47f), new Vector3(-dx, 0, -dy)));
        }

        Random hasard = new(7);
        foreach ((Vector3 position, Vector3 normale) in places.OrderBy(_ => hasard.Next()).ToList())
        {
            // Une LED cachée derrière un mur ne compte presque pas, sinon certains coins resteraient noirs
            if (leds.Any(led =>
                {
                    float distance = Vector3.Distance(led.Position, position);
                    return distance < 1.8f || (distance < DISTANCE_ENTRE_LED && Visible(position + normale * 0.12f, led.Position + led.Normale * 0.12f));
                })) continue;
            int quart = (position.X - Map.MapPosition.X > largeur / 2f ? 1 : 0) + (position.Z - Map.MapPosition.Z > longueur / 2f ? 2 : 0);
            leds.Add(new Led(position, normale, couleursLed[quart]));
        }
    }

    /// <summary>Lumière reçue en un point. decale : point légèrement à l'intérieur de la surface, pour tester les ombres</summary>
    private static Vector3 Eclairer(Vector3 point, Vector3 normale, Vector3 decale)
    {
        Vector3 total = ambiante;
        foreach (Led led in leds)
        {
            Vector3 source = led.Position + led.Normale * 0.12f;
            Vector3 vers = source - point;
            float distance = vers.Length();
            if (distance > PORTEE_LED) continue;

            float angle = normale == Vector3.Zero ? 0.7f : 0.3f + 0.7f * MathF.Max(Vector3.Dot(normale, vers / MathF.Max(distance, 0.01f)), 0);
            float bord = 1 - distance * distance / (PORTEE_LED * PORTEE_LED);
            float force = 2.1f * angle * bord * bord / (1 + 0.9f * distance * distance);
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
            if (EstMur(p.X, p.Z)) return false;
        }
        return true;
    }

    /// <summary>Lumière reçue par les joueurs et les balles, stockée dans une petite texture</summary>
    private static void CalculerGrille()
    {
        int l = largeur * PAR_CASE, h = longueur * PAR_CASE;
        grille = new Vector3[l, h];
        Image image = GenImageColor(l, h, Color.Black);
        for (int x = 0; x < l; x++)
        for (int y = 0; y < h; y++)
        {
            Vector3 p = Map.MapPosition + new Vector3((x + 0.5f) / PAR_CASE - 0.5f, 0.35f, (y + 0.5f) / PAR_CASE - 0.5f);
            grille[x, y] = EstMur(p.X, p.Z) ? ambiante : Eclairer(p, Vector3.Zero, p);
            ImageDrawPixel(ref image, x, y, VersCouleur(grille[x, y]));
        }
        textureLumiere = LoadTextureFromImage(image);
        SetTextureFilter(textureLumiere, TextureFilter.Bilinear);
        UnloadImage(image);
    }

    // La lumière va de 0 à 2, une couleur de 0 à 1
    private static Color VersCouleur(Vector3 l)
    {
        l = Vector3.Clamp(l / 2f, Vector3.Zero, Vector3.One) * 255f;
        return new Color((byte)l.X, (byte)l.Y, (byte)l.Z, (byte)255);
    }

    #endregion

    #region Modèles

    /// <summary>Découpe la map en triangles plus petits et enregistre la lumière des LED dans ses sommets</summary>
    public static Model CreerMap(Mesh source)
    {
        List<Sommet> sommets = new();
        for (int t = 0; t < source.TriangleCount; t++)
        {
            Sommet[] s = new Sommet[3];
            for (int i = 0; i < 3; i++)
            {
                int v = t * 3 + i;
                s[i] = new Sommet(
                    new Vector3(source.Vertices[v * 3], source.Vertices[v * 3 + 1], source.Vertices[v * 3 + 2]),
                    new Vector3(source.Normals[v * 3], source.Normals[v * 3 + 1], source.Normals[v * 3 + 2]),
                    new Vector2(source.TexCoords[v * 2], source.TexCoords[v * 2 + 1]), Color.White);
            }

            Sommet ab = Milieu(s[0], s[1]), bc = Milieu(s[1], s[2]), ca = Milieu(s[2], s[0]);
            foreach (Sommet[] petit in new[] { new[] { s[0], ab, ca }, new[] { ab, s[1], bc }, new[] { ca, bc, s[2] }, new[] { ab, bc, ca } })
            {
                Vector3 centre = (petit[0].Position + petit[1].Position + petit[2].Position) / 3f;
                foreach (Sommet sommet in petit)
                {
                    Vector3 monde = sommet.Position + Map.MapPosition;
                    Vector3 decale = Vector3.Lerp(sommet.Position, centre, 0.15f) + Map.MapPosition + sommet.Normale * 0.05f;
                    sommets.Add(sommet with { Couleur = VersCouleur(Eclairer(monde, sommet.Normale, decale)) });
                }
            }
        }
        UnloadMesh(source);
        return CreerModele(sommets);
    }

    private static Model CreerModeleLed()
    {
        List<Sommet> sommets = new();
        foreach (Led led in leds)
        {
            Vector3 cote = Vector3.Cross(led.Normale, Vector3.UnitY);
            // Support sombre puis tube allumé
            Boite(sommets, led.Position + led.Normale * -0.005f, cote * 0.40f, new Vector3(0, 0.045f, 0), led.Normale * 0.025f, new Color(14, 14, 18, 255));
            Vector3 tube = Vector3.Lerp(led.Couleur, Vector3.One, 0.22f) * 2f;
            Boite(sommets, led.Position + led.Normale * 0.025f, cote * 0.36f, new Vector3(0, 0.022f, 0), led.Normale * 0.015f, VersCouleur(tube));
        }
        return CreerModele(sommets);
    }

    private readonly record struct Sommet(Vector3 Position, Vector3 Normale, Vector2 Uv, Color Couleur);

    private static Sommet Milieu(Sommet a, Sommet b)
    {
        return new Sommet((a.Position + b.Position) / 2f, a.Normale, (a.Uv + b.Uv) / 2f, a.Couleur);
    }

    private static void Boite(List<Sommet> sommets, Vector3 centre, Vector3 x, Vector3 y, Vector3 z, Color couleur)
    {
        foreach ((Vector3 n, Vector3 u, Vector3 v) in new[] { (x, y, z), (-x, y, z), (y, x, z), (-y, x, z), (z, x, y), (-z, x, y) })
        {
            Vector3 normale = Vector3.Normalize(n);
            Vector3 a = centre + n - u - v, b = centre + n + u - v, c = centre + n + u + v, d = centre + n - u + v;
            if (Vector3.Dot(Vector3.Cross(b - a, c - a), n) < 0) (b, d) = (d, b);
            foreach (Vector3 p in new[] { a, b, c, a, c, d }) sommets.Add(new Sommet(p, normale, Vector2.Zero, couleur));
        }
    }

    private static Model CreerModele(List<Sommet> sommets)
    {
        Mesh mesh = new()
        {
            VertexCount = sommets.Count,
            TriangleCount = sommets.Count / 3,
            Vertices = (float*)MemAlloc((uint)(sommets.Count * 3 * sizeof(float))),
            Normals = (float*)MemAlloc((uint)(sommets.Count * 3 * sizeof(float))),
            TexCoords = (float*)MemAlloc((uint)(sommets.Count * 2 * sizeof(float))),
            Colors = (byte*)MemAlloc((uint)(sommets.Count * 4))
        };
        for (int i = 0; i < sommets.Count; i++)
        {
            ((Vector3*)mesh.Vertices)[i] = sommets[i].Position;
            ((Vector3*)mesh.Normals)[i] = sommets[i].Normale;
            ((Vector2*)mesh.TexCoords)[i] = sommets[i].Uv;
            ((Color*)mesh.Colors)[i] = sommets[i].Couleur;
        }
        UploadMesh(ref mesh, false);
        Model model = LoadModelFromMesh(mesh);
        model.Materials[0].Shader = shaderMap;
        return model;
    }

    #endregion
}
