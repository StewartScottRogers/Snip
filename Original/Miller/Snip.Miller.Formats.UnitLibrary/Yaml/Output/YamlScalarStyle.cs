namespace Snip.Miller.Formats.Yaml.Output;

/// <summary>How a YAML scalar is written.</summary>
internal enum YamlScalarStyle
{
    /// <summary>The text as it is.</summary>
    Plain,

    /// <summary>In single quotes, a <c>'</c> in the text doubled.</summary>
    SingleQuoted,

    /// <summary>In double quotes, with escapes.</summary>
    DoubleQuoted,

    /// <summary>A <c>|</c> block: the text's lines below the key, indented.</summary>
    Literal,
}
