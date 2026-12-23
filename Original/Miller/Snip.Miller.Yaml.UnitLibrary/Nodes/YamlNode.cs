namespace Snip.Miller.Yaml.Nodes;

/// <summary>
/// One value of a YAML document as written: a scalar, a sequence, a mapping or an alias. Nodes nest up to tens of
/// thousands of levels, so walk them with a list of your own, not by recursion.
/// </summary>
public abstract class YamlNode
{
    private protected YamlNode()
    {
    }

    /// <summary>Gets the line the node starts on, counted from one.</summary>
    public required long Line { get; init; }

    /// <summary>Gets the tag written on the node, or null when it has none or only <c>!</c>, which the library ignores.</summary>
    public YamlTag? Tag { get; init; }

    /// <summary>Gets the name after <c>&amp;</c>, or null when the node has no anchor.</summary>
    public string? Anchor { get; init; }
}
