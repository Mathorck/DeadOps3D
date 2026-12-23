namespace DeadOpsArcade3D.Services.Network;

using System.Text;

/// <summary>
///     One message of the main connection: text for an event, or bytes for a movement (see MovementFormat).
///     WebSocket has a kind of message for each. TCP only has lines of text: there, the bytes become S,base64.
///     Base64 never contains the end of a line, and no event starts with S, so the two cannot be confused
/// </summary>
public readonly struct Message
{
    private const string LINE_START = "S,";

    /// <summary>Creates an event</summary>
    public Message(string text)
    {
        Text = text;
    }

    /// <summary>Creates a movement. The bytes must not change any more: they can be sent later</summary>
    public Message(byte[] data)
    {
        Data = data;
    }

    /// <summary>Text of an event, null for a movement</summary>
    public string? Text { get; }

    /// <summary>Bytes of a movement, null for an event</summary>
    public byte[]? Data { get; }

    /// <summary>Reads a line received by TCP. False base64 stays a text, which means nothing and is ignored</summary>
    /// <param name="line">Without the end of the line</param>
    public static Message FromLine(string line)
    {
        if (!line.StartsWith(LINE_START, StringComparison.Ordinal)) return new Message(line);
        byte[] data = new byte[line.Length];
        return Convert.TryFromBase64Chars(line.AsSpan(LINE_START.Length), data, out int size) ? new Message(data[..size]) : new Message(line);
    }

    /// <summary>Writes the line to send by TCP, with its end</summary>
    public byte[] ToLine()
    {
        return Encoding.UTF8.GetBytes((Data != null ? LINE_START + Convert.ToBase64String(Data) : Text) + "\n");
    }
}
