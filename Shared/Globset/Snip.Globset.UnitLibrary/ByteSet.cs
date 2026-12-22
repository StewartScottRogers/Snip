namespace Snip.Globset;

/// <summary>A set of byte values, built up and then only read.</summary>
internal sealed class ByteSet
{
    private readonly bool[] _contains = new bool[256];

    /// <summary>Every byte.</summary>
    public static ByteSet All { get; } = new ByteSet().Complement();

    /// <summary>Every byte but <c>/</c>.</summary>
    public static ByteSet AllButSlash { get; } = Of((byte)'/').Complement();

    /// <summary>A set holding only <paramref name="value"/>.</summary>
    public static ByteSet Of(byte value)
    {
        ByteSet set = new();
        set.AddRange(value, value);
        return set;
    }

    public bool Contains(byte value) => _contains[value];

    /// <summary>Adds every byte from <paramref name="first"/> to <paramref name="last"/>, both included.</summary>
    public void AddRange(byte first, byte last) => _contains.AsSpan(first, last - first + 1).Fill(true);

    /// <summary>Takes <paramref name="value"/> out of the set.</summary>
    public void Remove(byte value) => _contains[value] = false;

    /// <summary>Adds the other case of every ASCII letter in the set.</summary>
    public void AddOtherAsciiCase()
    {
        for (int upper = 'A'; upper <= 'Z'; upper++)
        {
            int lower = upper + ('a' - 'A');
            bool either = _contains[upper] | _contains[lower];
            _contains[upper] = either;
            _contains[lower] = either;
        }
    }

    /// <summary>A new set holding exactly the bytes this one does not.</summary>
    public ByteSet Complement()
    {
        ByteSet complement = new();
        for (int value = 0; value < _contains.Length; value++)
        {
            complement._contains[value] = !_contains[value];
        }

        return complement;
    }
}
