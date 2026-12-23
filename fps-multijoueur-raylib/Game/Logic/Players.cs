using System.Numerics;
using DeadOpsArcade3D.Multiplayer;

namespace DeadOpsArcade3D.Game.GameElement;

/// <summary>
///     The players (logic). Static: the local player. Instances: the other players.
///     They are drawn by GameRenderer
/// </summary>
public class Player
{
    // Distance per step (60 steps per second)
    public const float PLAYER_SPEED = 0.03f;
    public const float SPRINT_SPEED = 0.05f;

    /// <summary>Hitbox of the local player against bullets (half size)</summary>
    private static readonly Vector3 halfSize = new(0.496f, 0.681f, 0.196f);

    #region Local player

    public static float Health = 100;
    public static int Bullet = Weapon.MAGAZINE_SIZE;
    public static string Name = "Player";

    public static int AnimIndex = Anim.IDLE;
    public static int AnimFrame;

    private static readonly Timer punchTimer = new(1f);

    /// <summary>Moves the local player, with collisions</summary>
    public static void Movement(in PlayerInput input)
    {
        float speed = input.Sprint ? SPRINT_SPEED : PLAYER_SPEED;
        float forwardSpeed = (input.Forward ? speed : 0) - (input.Backward ? PLAYER_SPEED : 0);
        float sideSpeed = (input.Right ? PLAYER_SPEED : 0) - (input.Left ? PLAYER_SPEED : 0);
        if (forwardSpeed == 0 && sideSpeed == 0) return;

        Vector3 forward = Vector3.Normalize(new Vector3(GameLogic.Direction.X, 0, GameLogic.Direction.Z));
        Vector3 right = new(-forward.Z, 0, forward.X);
        Vector3 movement = forward * forwardSpeed + right * sideSpeed;

        // Each axis is tested separately, to slide along walls
        const float WIDE = 0.15f, NARROW = 0.05f;
        Vector3 position = GameLogic.Position;
        if (!Map.HitsWall(position.X + movement.X, position.Z, WIDE, NARROW)) position.X += movement.X;
        if (!Map.HitsWall(position.X, position.Z + movement.Z, NARROW, WIDE)) position.Z += movement.Z;
        GameLogic.Position = position;
    }

    /// <summary>Chooses the animation the other players will see</summary>
    public static void Animation(in PlayerInput input)
    {
        punchTimer.Update(GameLogic.STEP);

        int newAnim;
        if (punchTimer.IsRunning) newAnim = Anim.PUNCH;
        else if (input.Forward || input.Backward || input.Left || input.Right) newAnim = Anim.WALK;
        else if (input.Jump) newAnim = Anim.JUMP;
        else if (input.Fire)
        {
            punchTimer.Start();
            newAnim = Anim.PUNCH;
        }
        else newAnim = input.Emote >= 0 ? input.Emote : Anim.IDLE;

        AnimFrame = newAnim == AnimIndex ? AnimFrame + 1 : 0;
        AnimIndex = newAnim;
    }

    public static bool IsHit(Vector3 point, float margin)
    {
        Vector3 offset = Vector3.Abs(point - GameLogic.Position);
        return offset.X <= halfSize.X + margin && offset.Y <= halfSize.Y + margin && offset.Z <= halfSize.Z + margin;
    }

    #endregion

    #region Other players

    /// <summary>The other players, by id</summary>
    public static readonly Dictionary<int, Player> PlayerList = new();

    private static readonly List<int> gone = new();

    public int animCurrentFrame;
    public int animIndex;
    public string Nickname = "";
    public Vector3 Position;
    public Vector3 PreviousPosition;

    /// <summary>Angle the player is facing, in radians</summary>
    public float Angle;

    private Vector3 serverPosition;
    private bool present;

    /// <summary>Applies a server message: it contains every connected player except us</summary>
    public static void Apply(PlayerState[] states)
    {
        foreach (Player player in PlayerList.Values) player.present = false;

        foreach (PlayerState state in states)
        {
            if (!PlayerList.TryGetValue(state.Id, out Player? player))
            {
                PlayerList[state.Id] = player = new Player();
                player.Position = player.PreviousPosition = state.Position;
            }

            player.present = true;
            player.Nickname = state.Nickname;
            player.serverPosition = state.Position;
            player.Angle = MathF.Atan2(state.Direction.X, state.Direction.Z);
            // Keep our own counter, unless it drifts too far
            if (player.animIndex != state.Anim || Math.Abs(player.animCurrentFrame - state.Frame) > 6)
                player.animCurrentFrame = state.Frame;
            player.animIndex = state.Anim;

            if (state.Fired) GameElement.Bullet.Fire(state.Position, state.Direction, player);
        }

        gone.Clear();
        foreach ((int id, Player player) in PlayerList)
            if (!player.present)
                gone.Add(id);
        foreach (int id in gone) PlayerList.Remove(id);
    }

    /// <summary>The server sends 30 positions per second: glide from one to the next</summary>
    public static void UpdateAll()
    {
        foreach (Player player in PlayerList.Values)
        {
            player.PreviousPosition = player.Position;
            player.animCurrentFrame++;
            if (Vector3.DistanceSquared(player.Position, player.serverPosition) > 4f)
                player.Position = player.PreviousPosition = player.serverPosition; // respawn
            else
                player.Position = Vector3.Lerp(player.Position, player.serverPosition, 0.4f);
        }
    }

    #endregion
}

/// <summary>Animation numbers in the characters' .glb files</summary>
public static class Anim
{
    public const int DANCE = 0, DEATH = 1, IDLE = 2, JUMP = 3, NO = 4, PUNCH = 5, RUN = 6, SIT = 7,
        STAND_UP = 8, THUMBS_UP = 9, WALK = 10, WALK_JUMP = 11, WAVE = 12, YES = 13;
}
