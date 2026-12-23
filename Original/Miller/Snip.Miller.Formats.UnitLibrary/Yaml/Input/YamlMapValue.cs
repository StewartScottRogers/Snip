namespace Snip.Miller.Formats.Yaml.Input;

/// <summary>A decoded mapping. As in Go, it does not know the order of its keys: <see cref="YamlRecordValueBuilder"/> takes that from the nodes.</summary>
/// <param name="hasTextKeys">Whether every key of the mapping is text, so that keys merged into it are taken as they are written.</param>
internal sealed class YamlMapValue(bool hasTextKeys) : YamlCollectionValue
{
    private readonly Dictionary<string, KeyValuePair<YamlScalarValue, YamlValue>> entries = new(StringComparer.Ordinal);

    /// <summary>Gets a value indicating whether every key is text.</summary>
    public bool HasTextKeys { get; } = hasTextKeys;

    /// <summary>Gets the entries, by <see cref="YamlScalarValue.KeyText"/>.</summary>
    public IReadOnlyDictionary<string, KeyValuePair<YamlScalarValue, YamlValue>> Entries => this.entries;

    /// <inheritdoc/>
    public override string GoTypeName => this.HasTextKeys ? "map[string]interface {}" : "map[interface {}]interface {}";

    /// <summary>Sets a key's value, replacing an earlier one.</summary>
    /// <param name="key">The key.</param>
    /// <param name="value">The value.</param>
    public void Put(YamlScalarValue key, YamlValue value) => this.entries[key.KeyText] = new(key, value);
}
