namespace Snip.Csvkit.Csvjson.Values;

/// <summary>
/// A Python <c>dict</c> (or <c>OrderedDict</c>) as csvjson builds and <c>json.loads</c> returns them: keys kept in
/// first-insertion order, and setting a key already present replaces its value in place. Keys are what csvjson
/// uses: strings, and the floats and <c>None</c> a header row read under <c>--quoting 2</c> can hold.
/// </summary>
internal sealed class PythonDict
{
    private static readonly object NoneKey = new();

    private readonly List<object?> keys = [];
    private readonly List<object?> values = [];
    private readonly Dictionary<object, int> positions = new(PythonKeyComparer.Instance);

    /// <summary>Gets the number of items (<c>len(d)</c>).</summary>
    public int Count => keys.Count;

    /// <summary>Gets the keys in order.</summary>
    public IReadOnlyList<object?> Keys => keys;

    /// <summary>Gets the items in order.</summary>
    public IEnumerable<KeyValuePair<object?, object?>> Items =>
        keys.Select((key, index) => new KeyValuePair<object?, object?>(key, values[index]));

    /// <summary><c>d[key] = value</c>.</summary>
    /// <param name="key">The key.</param>
    /// <param name="value">The value.</param>
    public void Set(object? key, object? value)
    {
        object lookup = key ?? NoneKey;
        if (positions.TryGetValue(lookup, out int position))
        {
            values[position] = value;
            return;
        }

        positions[lookup] = keys.Count;
        keys.Add(key);
        values.Add(value);
    }

    /// <summary><c>key in d</c>.</summary>
    /// <param name="key">The key.</param>
    /// <returns>Whether the key is present.</returns>
    public bool ContainsKey(object? key) => positions.ContainsKey(key ?? NoneKey);

    /// <summary><c>d.get(key)</c>.</summary>
    /// <param name="key">The key.</param>
    /// <returns>The value, or <see langword="null"/> when the key is absent.</returns>
    public object? Get(object? key) => positions.TryGetValue(key ?? NoneKey, out int position) ? values[position] : null;

    /// <summary>Keys compared as Python compares <c>str</c>, <c>float</c> and <c>None</c> keys: by value, <c>-0.0</c> equal to <c>0.0</c>, NaN equal to nothing.</summary>
    private sealed class PythonKeyComparer : IEqualityComparer<object>
    {
        public static readonly PythonKeyComparer Instance = new();

        public new bool Equals(object? x, object? y) => x is double left && y is double right ? left == right : object.Equals(x, y);

        public int GetHashCode(object obj) => obj switch
        {
            double number => number == 0 ? 0 : number.GetHashCode(),
            string text => StringComparer.Ordinal.GetHashCode(text),
            _ => 0,
        };
    }
}
