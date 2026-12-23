namespace DeadOpsArcade3D.Interfaces;

using System.Numerics;

/// <summary>Something the player can use with the mouse in a menu</summary>
public interface IWidget
{
    /// <summary>Draws the widget, call between BeginDrawing and EndDrawing</summary>
    void Draw();

    /// <summary>True if this point is over the widget</summary>
    /// <param name="mousePosition">Position of the mouse</param>
    bool CheckCollision(Vector2 mousePosition);
}
