using Snip.Miller.Yaml.Nodes;

namespace Snip.Miller.Yaml.Scanning;

/// <summary>A piece of YAML syntax and where it starts.</summary>
internal sealed record YamlToken(YamlTokenKind Kind, YamlMark Start)
{
    /// <summary>Gets the text of a scalar, the name of an anchor or alias, or the handle of a tag or a <c>%TAG</c> line.</summary>
    public string Value { get; init; } = string.Empty;

    /// <summary>Gets the rest of a tag after its handle, or the prefix a <c>%TAG</c> line gives the handle.</summary>
    public string Suffix { get; init; } = string.Empty;

    /// <summary>Gets how a scalar is written.</summary>
    public YamlScalarStyle Style { get; init; }

    /// <summary>Gets a value indicating whether a <c>%YAML</c> line names version 1.1, the only one the library takes.</summary>
    public bool IsVersionOneOne { get; init; }
}
