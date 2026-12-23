namespace Snip.Miller.Yaml.Nodes;

/// <summary>A list of nodes.</summary>
public sealed class YamlSequenceNode : YamlCollectionNode
{
    private readonly List<YamlNode> items = [];

    internal YamlSequenceNode(YamlCollectionStyle style)
        : base(style)
    {
    }

    /// <summary>Gets the items in the order of the text.</summary>
    public IReadOnlyList<YamlNode> Items => this.items;

    /// <inheritdoc/>
    internal override void Add(YamlNode child) => this.items.Add(child);
}
