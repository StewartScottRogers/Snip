namespace Snip.Csvkit.In2csv.Json;

/// <summary>
/// The <c>collections.OrderedDict</c> that <c>json.load(..., object_pairs_hook=OrderedDict)</c> builds from a JSON
/// object: keys in the order first seen, and a repeated key keeps its first place but takes its last value.
/// </summary>
internal sealed class PythonJsonObject
{
    private readonly List<string> keys = [];
    private readonly Dictionary<string, object?> values = new(StringComparer.Ordinal);

    /// <summary>Gets the keys in order.</summary>
    public IReadOnlyList<string> Keys => keys;

    /// <summary>Gets the number of keys.</summary>
    public int Count => keys.Count;

    /// <summary><c>od[key] = value</c>.</summary>
    /// <param name="key">The key.</param>
    /// <param name="value">The value.</param>
    public void Set(string key, object? value)
    {
        if (!values.ContainsKey(key))
        {
            keys.Add(key);
        }

        values[key] = value;
    }

    /// <summary><c>key in od</c>.</summary>
    /// <param name="key">The key.</param>
    /// <returns>Whether the key is present.</returns>
    public bool ContainsKey(string key) => values.ContainsKey(key);

    /// <summary><c>od.get(key)</c>.</summary>
    /// <param name="key">The key.</param>
    /// <returns>The value, or <see langword="null"/> (None) when the key is absent.</returns>
    public object? Get(string key) => values.GetValueOrDefault(key);
}
