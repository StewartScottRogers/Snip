namespace Snip.Miller.Yaml.Nodes;

/// <summary>A list of keys, each with a value. Repeated keys and <c>&lt;&lt;</c> are kept as written.</summary>
public sealed class YamlMappingNode : YamlCollectionNode
{
    private readonly List<KeyValuePair<YamlNode, YamlNode>> entries = [];
    private YamlNode? keyWithoutValue;

    internal YamlMappingNode(YamlCollectionStyle style)
        : base(style)
    {
    }

    /// <summary>Gets the keys and values in the order of the text.</summary>
    public IReadOnlyList<KeyValuePair<YamlNode, YamlNode>> Entries => this.entries;

    /// <inheritdoc/>
    internal override void Add(YamlNode child)
    {
        if (this.keyWithoutValue is null)
        {
            this.keyWithoutValue = child;
            return;
        }

        this.entries.Add(new(this.keyWithoutValue, child));
        this.keyWithoutValue = null;
    }
}
