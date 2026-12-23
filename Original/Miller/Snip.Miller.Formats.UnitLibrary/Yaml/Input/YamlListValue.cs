namespace Snip.Miller.Formats.Yaml.Input;

/// <summary>A decoded sequence.</summary>
/// <param name="items">The items, in order.</param>
internal sealed class YamlListValue(IReadOnlyList<YamlValue> items) : YamlCollectionValue
{
    /// <summary>Gets the items, in order.</summary>
    public IReadOnlyList<YamlValue> Items { get; } = items;

    /// <inheritdoc/>
    public override string GoTypeName => "[]interface {}";
}
