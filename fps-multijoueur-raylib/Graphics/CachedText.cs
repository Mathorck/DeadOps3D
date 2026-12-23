namespace DeadOpsArcade3D.Graphics;

/// <summary>A text that is only rebuilt when its value changes</summary>
/// <typeparam name="T">Type of the value shown</typeparam>
public class CachedText<T> where T : struct, IEquatable<T>
{
    private readonly Func<T, string> _create;
    private T _value;
    private string? _text;

    /// <summary>Creates the text</summary>
    /// <param name="create">Builds the text from the value</param>
    public CachedText(Func<T, string> create)
    {
        _create = create;
    }

    /// <summary>Text for this value</summary>
    public string Get(T value)
    {
        if (_text != null && _value.Equals(value)) return _text;
        _value = value;
        return _text = _create(value);
    }
}
