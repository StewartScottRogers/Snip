using System.Collections.Immutable;

namespace Snip.Jq.Json.Values;

/// <summary>
/// A jq object: its keys in the order they were first set, as jq keeps them until <c>-S</c> or <c>keys</c> sorts them.
/// It never changes; <see cref="With"/> and <see cref="WithMembersOf"/> give a changed one.
/// </summary>
public sealed class JqObject : JqValue
{
    // At this many keys a changed copy shares its members instead of copying them all.
    private const int SharedCount = 32;

    // Adding an object shares only when it has at most this fraction of the keys of the one it is added to: a larger one
    // costs as much as a flat copy of both.
    private const int SharedAdditionDivisor = 8;

    private readonly IReadOnlyList<string> keys;
    private readonly IReadOnlyDictionary<string, JqValue> values;

    /// <summary>
    /// Initializes a new instance of the <see cref="JqObject"/> class from <paramref name="members"/>
    /// in order. A key set again keeps its first position and takes the last value, as jq-1.8.2 reads
    /// <c>{"a":1,"b":2,"a":3}</c> as <c>{"a":3,"b":2}</c>.
    /// </summary>
    /// <param name="members">The key and value pairs.</param>
    public JqObject(IEnumerable<KeyValuePair<string, JqValue>> members)
    {
        ArgumentNullException.ThrowIfNull(members);
        List<string> order = [];
        Dictionary<string, JqValue> found = new(StringComparer.Ordinal);
        foreach (KeyValuePair<string, JqValue> member in members)
        {
            if (found.TryAdd(member.Key, member.Value))
            {
                order.Add(member.Key);
            }
            else
            {
                found[member.Key] = member.Value;
            }
        }

        keys = order;
        values = found;
    }

    private JqObject(ImmutableList<string> keys, ImmutableDictionary<string, JqValue> values)
    {
        this.keys = keys;
        this.values = values;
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

    /// <summary>
    /// Gets an object with one key set: a key it has keeps its position, a new one goes last; this object stays as it
    /// is. In a large object the two share what did not change, so that setting every key takes <c>n log n</c> time
    /// rather than the square of the number of keys.
    /// </summary>
    /// <param name="key">The key to set.</param>
    /// <param name="value">The value to give it.</param>
    /// <returns>The changed object.</returns>
    public JqObject With(string key, JqValue value)
    {
        ArgumentNullException.ThrowIfNull(key);
        ArgumentNullException.ThrowIfNull(value);
        if (Count < SharedCount)
        {
            return new JqObject(Members().Append(new(key, value)));
        }

        return Shared([new(key, value)]);
    }

    /// <summary>
    /// Gets an object with every key of <paramref name="other"/> set to its value there, in its order: a key this
    /// object has keeps its position, a new one goes last; both stay as they are. When a small object is added to a
    /// large one the result shares what did not change, so that building an object by adding to it again and again
    /// takes <c>n log n</c> time rather than the square of the number of keys.
    /// </summary>
    /// <param name="other">The object whose members to set.</param>
    /// <returns>The combined object.</returns>
    public JqObject WithMembersOf(JqObject other)
    {
        ArgumentNullException.ThrowIfNull(other);
        return Count < SharedCount || other.Count > Count / SharedAdditionDivisor
            ? new JqObject(Members().Concat(other.Members()))
            : Shared(other.Members());
    }

    private IEnumerable<KeyValuePair<string, JqValue>> Members() => keys.Select(name => KeyValuePair.Create(name, values[name]));

    private JqObject Shared(IEnumerable<KeyValuePair<string, JqValue>> changes)
    {
        ImmutableList<string> order = keys as ImmutableList<string> ?? [.. keys];
        ImmutableDictionary<string, JqValue> members = values as ImmutableDictionary<string, JqValue>
            ?? values.ToImmutableDictionary(StringComparer.Ordinal);
        foreach ((string key, JqValue value) in changes)
        {
            if (!members.ContainsKey(key))
            {
                order = order.Add(key);
            }

            members = members.SetItem(key, value);
        }

        return new JqObject(order, members);
    }
}
