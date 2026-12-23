namespace DeadOpsArcade3D.Services.Network;

using System.Buffers.Binary;
using System.Numerics;
using DeadOpsArcade3D.Models.Dtos;
using DeadOpsArcade3D.Models.Entities;
using DeadOpsArcade3D.Models.Enums;

/// <summary>
///     Bytes of the movements, sent 30 times per second: much smaller than text. Little endian.
///     State, 14 bytes: x, y, z (3 x int16, millimetres), yaw (uint16, a full turn), pitch (int16, a quarter turn up or down),
///     animation (byte), frame (uint16, starts again at 0 after 65535), feet (byte, from 0 to 1)
///     Move, client to server, 19 bytes: sequence (int32), flags (byte, bit 0: the snapshots arrive by UDP), state.
///     By UDP, the token of the player (uint64) comes before: 27 bytes
///     Snapshot, server to client: sequence (int32), then for each other player: id (uint16), state
/// </summary>
internal static class MovementFormat
{
    /// <summary>Size of the token, before a move sent by UDP</summary>
    public const int TOKEN_SIZE = 8;

    /// <summary>Size of a state</summary>
    public const int STATE_SIZE = 14;

    /// <summary>Size of a move, without the token</summary>
    public const int MOVE_SIZE = SEQUENCE_SIZE + FLAGS_SIZE + STATE_SIZE;

    /// <summary>A bigger datagram would be cut by the network, and lost if a single piece is lost</summary>
    public const int MAX_SNAPSHOT_SIZE = 1200;

    /// <summary>Size of a player in a snapshot</summary>
    public const int ENTRY_SIZE = ID_SIZE + STATE_SIZE;

    /// <summary>Biggest number of a player. A single byte would be used up after 255 connections</summary>
    public const int MAX_ID = ushort.MaxValue;

    private const int SEQUENCE_SIZE = 4;
    private const int FLAGS_SIZE = 1;
    private const int ID_SIZE = 2;
    private const byte HEARS_FLAG = 1;

    // Places in a state
    private const int Y = 2;
    private const int Z = 4;
    private const int YAW = 6;
    private const int PITCH = 8;
    private const int ANIMATION = 10;
    private const int FRAME = 11;
    private const int FEET = 13;

    private const float POSITION_SCALE = 1000f; // 1 mm, up to 32.767. The map goes from -17 to 28
    private const float YAW_SCALE = (ushort.MaxValue + 1) / MathF.Tau; // 0.0055 degree
    private const float PITCH_SCALE = short.MaxValue / (MathF.PI / 2); // 0.0027 degree
    private const float FEET_SCALE = byte.MaxValue; // 4 mm

    /// <summary>Writes the token of a player, before a move sent by UDP</summary>
    public static void WriteToken(Span<byte> target, ulong token)
    {
        BinaryPrimitives.WriteUInt64LittleEndian(target, token);
    }

    /// <summary>Reads the token of a datagram. The move comes after it</summary>
    /// <returns>False if the size is wrong</returns>
    public static bool TryReadToken(ReadOnlySpan<byte> datagram, out ulong token)
    {
        token = 0;
        return datagram.Length == TOKEN_SIZE + MOVE_SIZE && BinaryPrimitives.TryReadUInt64LittleEndian(datagram, out token);
    }

    /// <summary>Writes the state of the player of this PC</summary>
    /// <param name="target">At least MOVE_SIZE bytes</param>
    /// <param name="player">Player of this PC</param>
    /// <param name="sequence">Increases with each state: the server ignores the old ones</param>
    /// <param name="hears">True if the snapshots of the server arrive by UDP</param>
    public static void WriteMove(Span<byte> target, LocalPlayer player, int sequence, bool hears)
    {
        BinaryPrimitives.WriteInt32LittleEndian(target, sequence);
        target[SEQUENCE_SIZE] = hears ? HEARS_FLAG : (byte)0;
        WriteState(target[(SEQUENCE_SIZE + FLAGS_SIZE)..], player);
    }

    /// <summary>Reads a move. The server passes the state on as it is</summary>
    /// <returns>False if it is not valid</returns>
    public static bool TryReadMove(ReadOnlySpan<byte> move, out int sequence, out bool hears, out ReadOnlySpan<byte> state)
    {
        sequence = 0;
        hears = false;
        state = default;
        if (move.Length != MOVE_SIZE) return false;

        sequence = BinaryPrimitives.ReadInt32LittleEndian(move);
        hears = (move[SEQUENCE_SIZE] & HEARS_FLAG) != 0;
        state = move[(SEQUENCE_SIZE + FLAGS_SIZE)..];
        return IsValid(state);
    }

    /// <summary>Writes the start of a snapshot. The players come after it</summary>
    /// <returns>Number of bytes written</returns>
    public static int WriteSnapshot(Span<byte> target, int sequence)
    {
        BinaryPrimitives.WriteInt32LittleEndian(target, sequence);
        return SEQUENCE_SIZE;
    }

    /// <summary>Writes a player of a snapshot</summary>
    /// <returns>Number of bytes written</returns>
    public static int WriteEntry(Span<byte> target, int id, ReadOnlySpan<byte> state)
    {
        BinaryPrimitives.WriteUInt16LittleEndian(target, (ushort)id);
        state.CopyTo(target[ID_SIZE..]);
        return ENTRY_SIZE;
    }

    /// <summary>Reads a snapshot</summary>
    /// <returns>Null if it is not valid</returns>
    public static DtoSnapshot? ReadSnapshot(ReadOnlySpan<byte> snapshot)
    {
        if (snapshot.Length < SEQUENCE_SIZE || (snapshot.Length - SEQUENCE_SIZE) % ENTRY_SIZE != 0) return null;

        DtoPlayerState[] states = new DtoPlayerState[(snapshot.Length - SEQUENCE_SIZE) / ENTRY_SIZE];
        for (int i = 0; i < states.Length; i++)
        {
            ReadOnlySpan<byte> entry = snapshot.Slice(SEQUENCE_SIZE + i * ENTRY_SIZE, ENTRY_SIZE);
            if (!IsValid(entry[ID_SIZE..])) return null;
            states[i] = ReadState(BinaryPrimitives.ReadUInt16LittleEndian(entry), entry[ID_SIZE..]);
        }
        return new DtoSnapshot(BinaryPrimitives.ReadInt32LittleEndian(snapshot), states);
    }

    /// <summary>All the values of the other fields exist: only the animation can be wrong</summary>
    private static bool IsValid(ReadOnlySpan<byte> state)
    {
        return Enum.IsDefined((AnimationState)state[ANIMATION]);
    }

    private static void WriteState(Span<byte> target, LocalPlayer player)
    {
        Vector3 direction = player.Direction;
        float yaw = MathF.Atan2(direction.X, direction.Z), pitch = MathF.Asin(Math.Clamp(direction.Y, -1f, 1f));

        BinaryPrimitives.WriteInt16LittleEndian(target, ToShort(player.Position.X * POSITION_SCALE));
        BinaryPrimitives.WriteInt16LittleEndian(target[Y..], ToShort(player.Position.Y * POSITION_SCALE));
        BinaryPrimitives.WriteInt16LittleEndian(target[Z..], ToShort(player.Position.Z * POSITION_SCALE));
        BinaryPrimitives.WriteUInt16LittleEndian(target[YAW..], unchecked((ushort)(int)MathF.Round(yaw * YAW_SCALE)));
        BinaryPrimitives.WriteInt16LittleEndian(target[PITCH..], ToShort(pitch * PITCH_SCALE));
        target[ANIMATION] = (byte)player.Animation;
        BinaryPrimitives.WriteUInt16LittleEndian(target[FRAME..], unchecked((ushort)player.AnimationFrame));
        target[FEET] = (byte)MathF.Round(Math.Clamp(player.Feet, 0f, 1f) * FEET_SCALE);
    }

    private static DtoPlayerState ReadState(int id, ReadOnlySpan<byte> state)
    {
        Vector3 position = new Vector3(BinaryPrimitives.ReadInt16LittleEndian(state), BinaryPrimitives.ReadInt16LittleEndian(state[Y..]),
            BinaryPrimitives.ReadInt16LittleEndian(state[Z..])) / POSITION_SCALE;
        (float sinYaw, float cosYaw) = MathF.SinCos(BinaryPrimitives.ReadUInt16LittleEndian(state[YAW..]) / YAW_SCALE);
        (float sinPitch, float cosPitch) = MathF.SinCos(BinaryPrimitives.ReadInt16LittleEndian(state[PITCH..]) / PITCH_SCALE);
        return new DtoPlayerState(id, position, new Vector3(sinYaw * cosPitch, sinPitch, cosYaw * cosPitch), (AnimationState)state[ANIMATION],
            BinaryPrimitives.ReadUInt16LittleEndian(state[FRAME..]), state[FEET] / FEET_SCALE);
    }

    private static short ToShort(float value)
    {
        return (short)Math.Clamp(MathF.Round(value), short.MinValue, short.MaxValue);
    }
}
