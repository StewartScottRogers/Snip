namespace Snip.Jq.Json.Values;

/// <summary>A jq object: its keys in the order they were first set, as jq keeps them until <c>-S</c> or <c>keys</c> sorts them.</summary>
public sealed class JqObject : JqValue
{
    private readonly List<string> keys = [];
    private readonly Dictionary<string, JqValue> values = new(StringComparer.Ordinal);

    /// <summary>
    /// Initializes a new instance of the <see cref="JqObject"/> class from <paramref name="members"/>
    /// in order. A key set again keeps its first position and takes the last value, as jq-1.8.2 reads
    /// <c>{"a":1,"b":2,"a":3}</c> as <c>{"a":3,"b":2}</c>.
    /// </summary>
    /// <param name="members">The key and value pairs.</param>
    public JqObject(IEnumerable<KeyValuePair<string, JqValue>> members)
    {
        ArgumentNullException.ThrowIfNull(members);
        foreach (KeyValuePair<string, JqValue> member in members)
        {
            if (values.TryAdd(member.Key, member.Value))
            {
                keys.Add(member.Key);
            }
            else
            {
                values[member.Key] = member.Value;
            }
        }
    }

    /// <summary>Gets the keys in the order they were first set.</summary>
    public IReadOnlyList<string> Keys => keys;

    /// <summary>Gets the number of keys.</summary>
    public int Count => keys.Count;

    /// <inheritdoc/>
    public override JqValueKind Kind => JqValueKind.Object;

    /// <summary>Gets the value of <paramref name="key"/>, if the object has it.</summary>
    /// <param name="key">The key to look up.</param>
    /// <param name="value">The value of the key, or <see langword="null"/> when it is missing.</param>
    /// <returns><see langword="true"/> when the object has the key.</returns>
    public bool TryGetValue(string key, [System.Diagnostics.CodeAnalysis.NotNullWhen(true)] out JqValue? value)
    {
        return values.TryGetValue(key, out value);
    }
}
