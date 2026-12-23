namespace Snip.Miller.Yaml.Nodes;

/// <summary>How a scalar is written.</summary>
public enum YamlScalarStyle
{
    /// <summary>Without quotes, or left out altogether.</summary>
    Plain,

    /// <summary>In <c>'</c> quotes.</summary>
    SingleQuoted,

    /// <summary>In <c>"</c> quotes.</summary>
    DoubleQuoted,

    /// <summary>A block after <c>|</c>, which keeps its line breaks.</summary>
    Literal,

    /// <summary>A block after <c>&gt;</c>, whose lines are joined.</summary>
    Folded,
}
