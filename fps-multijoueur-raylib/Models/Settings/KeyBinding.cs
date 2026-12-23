namespace DeadOpsArcade3D.Models.Settings;

/// <summary>A key chosen by the player</summary>
public record KeyBinding
{
    /// <summary>Creates a binding</summary>
    /// <param name="key">Raylib key, which is the position of the key on an American keyboard</param>
    /// <param name="label">What is really written on the player's key</param>
    public KeyBinding(KeyboardKey key, string label)
    {
        Key = key;
        Label = label;
    }

    /// <summary>Raylib key, which is the position of the key on an American keyboard</summary>
    public KeyboardKey Key { get; }

    /// <summary>What is really written on the player's key</summary>
    public string Label { get; }
}
