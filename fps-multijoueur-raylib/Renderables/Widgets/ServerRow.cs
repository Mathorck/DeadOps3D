namespace DeadOpsArcade3D.Renderables.Widgets;

using System.Numerics;
using DeadOpsArcade3D.Interfaces;
using DeadOpsArcade3D.Models.Dtos;
using static Raylib_cs.Raylib;

/// <summary>
///     One row of the server list
/// </summary>
public class ServerRow : IWidget
{
    private readonly DtoFoundServer _server;
    private readonly Rectangle _area;

    /// <summary>Creates a row</summary>
    /// <param name="server">Game found on the network</param>
    /// <param name="index">Position in the list</param>
    public ServerRow(DtoFoundServer server, int index)
    {
        _server = server;
        _area = new Rectangle(
            GetScreenWidth() / 2 - WidgetLayout.ServerWidth / 2,
            WidgetLayout.TopMenuHeight + (index + 1) * (WidgetLayout.ServerHeight + WidgetLayout.SpaceBetweenServers),
            WidgetLayout.ServerWidth,
            WidgetLayout.ServerHeight
        );
    }

    /// <inheritdoc />
    public bool CheckCollision(Vector2 mousePosition)
    {
        return CheckCollisionPointRec(mousePosition, _area);
    }

    /// <inheritdoc />
    public void Draw()
    {
        DrawRectangleRec(_area, CheckCollision(GetMousePosition()) ? Color.Gray : Color.DarkGray);

        int fontSize = WidgetLayout.FontSize * 3 / 4, y = (int)(_area.Y + _area.Height / 2) - fontSize / 2;
        string players = _server.PlayerCount == 1 ? "1 joueur" : $"{_server.PlayerCount} joueurs";
        DrawText(_server.Name, (int)_area.X + fontSize, y, fontSize, Color.White);
        DrawText(_server.Ip, (int)(_area.X + _area.Width * 0.52f), y, fontSize, Color.LightGray);
        DrawText(players, (int)(_area.X + _area.Width) - MeasureText(players, fontSize) - fontSize, y, fontSize, Color.White);
    }
}
