namespace Snip.Miller.Yaml.Nodes;

/// <summary>A piece of text, not yet read as a number, a null or anything else.</summary>
public sealed class YamlScalarNode : YamlNode
{
    internal YamlScalarNode(string value, YamlScalarStyle style)
    {
        this.Value = value;
        this.Style = style;
    }

    /// <summary>Gets the text, with quotes removed, escapes decoded and lines folded.</summary>
    public string Value { get; }

    /// <summary>Gets how the text is written.</summary>
    public YamlScalarStyle Style { get; }
}
