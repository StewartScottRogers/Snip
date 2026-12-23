namespace Snip.Miller.Yaml.Nodes;

/// <summary>How a sequence or mapping is written.</summary>
public enum YamlCollectionStyle
{
    /// <summary>By indentation.</summary>
    Block,

    /// <summary>In brackets or braces, or as a <c>key: value</c> pair inside brackets.</summary>
    Flow,
}
