namespace Snip.Miller.Yaml.Nodes;

/// <summary>A node that holds other nodes.</summary>
public abstract class YamlCollectionNode : YamlNode
{
    private protected YamlCollectionNode(YamlCollectionStyle style) => this.Style = style;

    /// <summary>Gets how the collection is written.</summary>
    public YamlCollectionStyle Style { get; }

    /// <summary>Adds the next node inside this one, in the order of the text.</summary>
    internal abstract void Add(YamlNode child);
}
