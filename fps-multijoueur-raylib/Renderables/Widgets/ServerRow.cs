namespace DeadOpsArcade3D.Renderables.Widgets;

using System.Numerics;
using DeadOpsArcade3D.Graphics;
using DeadOpsArcade3D.Interfaces;
using DeadOpsArcade3D.Models.Dtos;
using static Raylib_cs.Raylib;

/// <summary>
///     One row of the server list
/// </summary>
public class ServerRow : IWidget
{
    private const float TEXT_SIZE = 3f, SMALL_SIZE = 2.4f; // in units of the layout
    private const string WIDEST_COUNT = "99 joueurs";

    private readonly DtoFoundServer _server;
    private readonly Rectangle _area;
    private readonly Color _color;

    /// <summary>Creates a row</summary>
    /// <param name="server">Game found on the network</param>
    /// <param name="area">Position and size of the row</param>
    /// <param name="color">Colour of the row under the mouse</param>
    public ServerRow(DtoFoundServer server, Rectangle area, Color color)
    {
        _server = server;
        _area = area;
        _color = color;
    }

    /// <inheritdoc />
    public bool CheckCollision(Vector2 mousePosition)
    {
        return CheckCollisionPointRec(mousePosition, _area);
    }

    /// <inheritdoc />
    public void Draw()
    {
        float unit = UiLayout.Unit, padding = 2 * unit, small = SMALL_SIZE * unit;
        bool hovered = CheckCollision(GetMousePosition());
        DrawRectangleRec(_area, hovered ? UiColors.RowHover : UiColors.Row);
        if (hovered) DrawRectangleRec(_area with { Width = unit * 0.7f }, _color);

        string right = hovered ? "Rejoindre" : _server.PlayerCount == 1 ? "1 joueur" : $"{_server.PlayerCount} joueurs";
        float smallY = _area.Y + (_area.Height - small) / 2, rightX = _area.X + _area.Width - padding - UiText.Measure(right, small);
        float ipX = _area.X + _area.Width - 2 * padding - UiText.Measure(WIDEST_COUNT, small) - UiText.Measure(_server.Ip, small);
        float size = UiText.Fit(_server.Name, TEXT_SIZE * unit, ipX - _area.X - 2 * padding);
        UiText.Draw(_server.Name, _area.X + padding, _area.Y + (_area.Height - size) / 2, size, UiColors.Text);
        UiText.Draw(_server.Ip, ipX, smallY, small, UiColors.Dim);
        UiText.Draw(right, rightX, smallY, small, hovered ? _color : UiColors.Text);
    }
}
