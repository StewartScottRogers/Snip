using Snip.Miller.Yaml.Nodes;

namespace Snip.Miller.Yaml.Parsing;

/// <summary>One step through a document, in the order of its text.</summary>
internal sealed record YamlEvent(YamlEventKind Kind, long Line)
{
    /// <summary>Gets the text of a scalar or the name of an alias.</summary>
    public string Value { get; init; } = string.Empty;

    /// <summary>Gets how a scalar is written.</summary>
    public YamlScalarStyle ScalarStyle { get; init; }

    /// <summary>Gets how a sequence or mapping is written.</summary>
    public YamlCollectionStyle CollectionStyle { get; init; }

    /// <summary>Gets the node's tag, or null.</summary>
    public YamlTag? Tag { get; init; }

    /// <summary>Gets the node's anchor, or null.</summary>
    public string? Anchor { get; init; }
}
