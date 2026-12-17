using System.Collections;

namespace Snip.Miller.Records;

/// <summary>
/// Miller's ordered map from field names to values: a record, or a map value. Names keep the
/// order they were first put in; replacing a value, renaming and removing keep the others' order.
/// </summary>
public sealed class MillerMap : IEnumerable<KeyValuePair<string, MillerValue>>
{
    private readonly List<string> names = [];
    private readonly Dictionary<string, MillerValue> values = new(StringComparer.Ordinal);

    /// <summary>Gets the number of fields.</summary>
    public int Count => this.names.Count;

    /// <summary>Gets the field names in order.</summary>
    public IReadOnlyList<string> Names => this.names;

    /// <summary>Tells whether the map has a field named <paramref name="name"/>.</summary>
    /// <param name="name">The field name.</param>
    /// <returns><see langword="true"/> when the field is present.</returns>
    public bool Contains(string name) => this.values.ContainsKey(name);

    /// <summary>Gets a field's value, or <see cref="MillerValue.Absent"/> when there is no such field.</summary>
    /// <param name="name">The field name.</param>
    /// <returns>The value.</returns>
    public MillerValue Get(string name) => this.values.TryGetValue(name, out MillerValue? value) ? value : MillerValue.Absent;

    /// <summary>Sets a field: in its place when the name is present, otherwise at the end.</summary>
    /// <param name="name">The field name.</param>
    /// <param name="value">The value.</param>
    public void Put(string name, MillerValue value)
    {
        ArgumentNullException.ThrowIfNull(value);
        if (this.values.TryAdd(name, value))
        {
            this.names.Add(name);
            return;
        }

        this.values[name] = value;
    }

    /// <summary>Sets a field: in its place when the name is present, otherwise at the start (as <c>cat -n</c> does).</summary>
    /// <param name="name">The field name.</param>
    /// <param name="value">The value.</param>
    public void PutAtStart(string name, MillerValue value)
    {
        ArgumentNullException.ThrowIfNull(value);
        if (this.values.TryAdd(name, value))
        {
            this.names.Insert(0, name);
            return;
        }

        this.values[name] = value;
    }

    /// <summary>Removes a field.</summary>
    /// <param name="name">The field name.</param>
    /// <returns><see langword="true"/> when the field was present.</returns>
    public bool Remove(string name)
    {
        if (!this.values.Remove(name))
        {
            return false;
        }

        this.names.Remove(name);
        return true;
    }

    /// <summary>
    /// Renames a field as mlr 6.24.0's <c>rename</c> does: in its place when <paramref name="newName"/>
    /// is absent; otherwise the field named <paramref name="newName"/> takes the value in its own
    /// place and <paramref name="oldName"/> is removed (so renaming a field to its own name removes it).
    /// Nothing changes when <paramref name="oldName"/> is absent.
    /// </summary>
    /// <param name="oldName">The field's present name.</param>
    /// <param name="newName">The field's new name.</param>
    public void Rename(string oldName, string newName)
    {
        ArgumentNullException.ThrowIfNull(newName);
        if (!this.values.TryGetValue(oldName, out MillerValue? value))
        {
            return;
        }

        if (this.values.ContainsKey(newName))
        {
            this.values[newName] = value;
            this.Remove(oldName);
            return;
        }

        this.values.Remove(oldName);
        this.values.Add(newName, value);
        this.names[this.names.IndexOf(oldName)] = newName;
    }

    /// <summary>Copies the map, copying every map and array inside it too.</summary>
    /// <returns>A map that shares no map with this one.</returns>
    public MillerMap Copy()
    {
        MillerMap copy = new();
        foreach (string name in this.names)
        {
            copy.Put(name, this.values[name].DeepCopy());
        }

        return copy;
    }

    /// <summary>Enumerates the fields in order.</summary>
    /// <returns>The fields as name and value pairs.</returns>
    public IEnumerator<KeyValuePair<string, MillerValue>> GetEnumerator()
    {
        foreach (string name in this.names)
        {
            yield return new KeyValuePair<string, MillerValue>(name, this.values[name]);
        }
    }

    /// <inheritdoc/>
    IEnumerator IEnumerable.GetEnumerator() => this.GetEnumerator();
}
