using System.Numerics;
using DeadOpsArcade3D.Game.GameElement;
using static Raylib_cs.Raylib;
using DeadOpsArcade3D.Launcher.LauncherElement;

namespace DeadOpsArcade3D.Game;

public static class Gui
{
    private static Texture2D minimap;

    // These texts are only rebuilt when their value changes
    private static readonly CachedText<Vector3> positionText = new(p => $"Position: [{p.X} | {p.Y} | {p.Z}]");
    private static readonly CachedText<float> healthText = new(health => $"{health}");
    private static readonly CachedText<int> ammoText = new(ammo => $"Balles: {ammo}");

    private class CachedText<T>(Func<T, string> create) where T : struct, IEquatable<T>
    {
        private T value;
        private string? text;

        public string Get(T newValue)
        {
            if (text != null && value.Equals(newValue)) return text;
            value = newValue;
            return text = create(newValue);
        }
    }

    public static bool IsTabOpen = false;

    public static bool IsSettingsOpen = false;

    private static bool isDraggingSensitivity = false;

    private static readonly Rectangle healthBar = new(20, GetScreenHeight() - 80, 180, 60);

    #region Sys
    /// <summary>
    ///     Draws the GUI
    /// </summary>
    public static void Render()
    {
        Crosshair();
        MiniMap();
        HealthAndAmmo();
        if (IsTabOpen)
            ShowTab();
        if (IsSettingsOpen)
            Settings();
        Debug();
    }
    
    public static void Init(Image mapImage)
    {
        minimap = LoadTextureFromImage(mapImage);
    }
    public static void Unload()
    {
        UnloadTexture(minimap);
    }
    #endregion

    #region Crosshair
    /// <summary>
    ///     Draws the crosshair
    /// </summary>
    private static void Crosshair()
    {
        int crossWidth = 20;
        int crossHeight = 20;
        int crossWeight = 2;


        int width = GetScreenWidth();
        int height = GetScreenHeight();

        DrawRectangle(width / 2 - crossWidth / 2, height / 2 - crossWeight / 2, crossWidth, crossWeight, Color.RayWhite);

        DrawRectangle(width / 2 - crossWeight / 2, height / 2 - crossHeight / 2, crossWeight, crossHeight, Color.RayWhite);
    }
    #endregion
    
    #region Debug
    private static void Debug()
    {
        Vector3 p = GameLogic.Position;
        DrawText(positionText.Get(new Vector3(MathF.Round(p.X, 1), MathF.Round(p.Y, 1), MathF.Round(p.Z, 1))), 20, 30, 20, Color.RayWhite);
        DrawFPS(10, 10);
    }

    #endregion

    private static void MiniMap()
    {
        DrawTextureEx(minimap, new Vector2(GetScreenWidth() - minimap.Width * 4 - 20, 20), 0.0f, 4.0f,
            Color.White);
        DrawRectangleLines(GetScreenWidth() - minimap.Width * 4 - 20, 20, minimap.Width * 4,
            minimap.Height * 4, Color.Green);

        // Draw player position radar
        Vector2 playerPos = new(GameLogic.Position.X, GameLogic.Position.Z);

        int playerCellX = (int)(playerPos.X - Map.MapPosition.X + 0.5f);
        int playerCellY = (int)(playerPos.Y - Map.MapPosition.Z + 0.5f);

        DrawRectangle(GetScreenWidth() - minimap.Width * 4 - 20 + playerCellX * 4, 20 + playerCellY * 4, 4, 4,
            Color.Red);
    }

    private static void HealthAndAmmo()
    {
        int screenWidth = GetScreenWidth();
        int screenHeight = GetScreenHeight();

        DrawRectangleRounded(healthBar, 0.3f, 2, new Color(100, 100, 100, 100));
        DrawText("Vie", 40, screenHeight - 50, 20, Color.Yellow);
        DrawText(healthText.Get(Player.Health), 90, screenHeight - 70, 50, Color.Yellow);

        DrawRectangle(screenWidth - 220, screenHeight - 60, 200, 40, Color.Gray);
        DrawText(ammoText.Get(Player.Bullet), screenWidth - 215, screenHeight - 55, 20, Color.White);

        if (Player.Bullet == 0)
        {
            DrawText("Recharger [R]", screenWidth - 230, screenHeight - 100, 32, Color.Red);
        }
    }

    #region Tab

    private static void ShowTab()
    {
        float sHeight = GetScreenHeight();
        float sWidth = GetScreenWidth();

        int tabWidth = 400;
        int tabPaddingR = (int)(sWidth - tabWidth * 2);
        
        DrawRectangle(
            (int)(tabWidth),
            50,
            tabPaddingR,
            (int)(sHeight - 100),
            new Color(0, 0, 0, 100)
        );
        
        int hgt = 60;
        
        DrawPlayerElement(Player.Name, ref hgt, tabWidth, tabPaddingR);
        hgt += 20;
        
        foreach (Player plr in Player.PlayerList.Values)
        {
            DrawPlayerElement(plr.Nickname, ref hgt, tabWidth, tabPaddingR);
            hgt += 20;
        }
    }

    private static void DrawPlayerElement(string nickname, ref int hgt, int tabWidth, int tabPaddingR)
    {
        int elementHeight = 30; 
        DrawRectangle(
            tabWidth + 5,
            hgt,
            tabPaddingR - 10,
            elementHeight,
            new Color(0, 0, 0, 100)
        );

        DrawText(
            nickname,
            tabWidth + 10,
            hgt + 5,
            20,
            Color.White
        );
        
        hgt += elementHeight;
    }

    #endregion

    #region Params
    
    public static void Settings()
    {
        const float BUTTON_SPACING = 50f;

        Vector2 BackRecSize = new(GetScreenWidth() * 0.5f, 3 * 100f);
        Vector2 BackRecPosition = new(GetScreenWidth() * 0.5f - BackRecSize.X * 0.5f, GetScreenHeight() * 0.5f - BackRecSize.Y * 0.5f);
        Rectangle backRec = new(BackRecPosition, BackRecSize);

        Vector2 SensitivitySize = new(backRec.X - 10, 10f);
        Vector2 SensitivityPosition = new(BackRecPosition.X + SensitivitySize.X * 0.5f, backRec.Y + backRec.Height / 2 - BUTTON_SPACING / 2);
        Rectangle sensitivityRec = new(SensitivityPosition, SensitivitySize);

        Vector2 SensitivityFillSize = new((sensitivityRec.Width) * (GameLoop.sensitivity * 10), SensitivitySize.Y);
        Vector2 SensitivityFillPosition = new(SensitivityPosition.X, SensitivityPosition.Y);
        Rectangle sensitivityFillRec = new(SensitivityFillPosition, SensitivityFillSize);

        Vector2 btnQuitSize = new(backRec.Width - 3 * BUTTON_SPACING, 50f);
        Vector2 btnQuitPosition = new(backRec.X + backRec.Width/2 - btnQuitSize.X/2, backRec.Y + backRec.Height/2 + BUTTON_SPACING / 2);
        Rectangle btnQuit = new(btnQuitPosition, btnQuitSize);

        Button button = new(btnQuit, "Quitter", Color.Red, Color.White, new(209, 14, 0, 255), Color.White);

        int fontSize = 25;
        float padding = 10;

        //DrawRectangleRec(backRec, new(0, 0, 0, 100));

        if (IsMouseButtonReleased(MouseButton.Left))
            isDraggingSensitivity = false;

        if (CheckCollisionPointRec(GetMousePosition(), sensitivityRec))
        {
            SetMouseCursor(MouseCursor.PointingHand);
            if (IsMouseButtonDown(MouseButton.Left))
                isDraggingSensitivity = true;
        }
        else
            SetMouseCursor(MouseCursor.Default);

        if (isDraggingSensitivity)
        {
            GameLoop.sensitivity = ((GetMousePosition().X - sensitivityRec.X) / sensitivityRec.Width) / 10;
        }

        if (GameLoop.sensitivity * 10 < GameLoop.MIN_SENSITIVITY - 0.01f)
            GameLoop.sensitivity = GameLoop.MIN_SENSITIVITY / 10;
        else if (GameLoop.sensitivity * 100 > GameLoop.MAX_SENSITIVITY)
            GameLoop.sensitivity = GameLoop.MAX_SENSITIVITY / 100;


        if (button.CheckCollision(GetMousePosition()))
        {
            SetMouseCursor(MouseCursor.PointingHand);
            if(IsMouseButtonDown(MouseButton.Left))
                GameLoop.shouldClose = true;

        }
        button.Draw();
        button.DrawContour(Color.Black, 1);



        DrawRectangleRounded(backRec, 0.075f, 1, new(0, 0, 0, 100));

        DrawRectangleRounded(sensitivityRec, 1f, 100, Color.Gray);
        DrawRectangleRounded(sensitivityFillRec, 1f, 100, Color.Black);

        DrawText($"Sensibilité", (int)(sensitivityRec.X - MeasureText("Sensibilité", fontSize) - padding), (int)(sensitivityRec.Y + sensitivityRec.Height*0.5f - fontSize*0.5f), fontSize, Color.White);
        DrawText($"{Math.Round(GameLoop.sensitivity * 100, 2)}", (int)(sensitivityRec.X + sensitivityRec.Width + MeasureText($"{Math.Round(GameLoop.sensitivity * 100, 2)}", fontSize) + padding), (int)(sensitivityRec.Y + sensitivityRec.Height*0.5f - fontSize*0.5f), fontSize, Color.White);
    }
    
    #endregion
}