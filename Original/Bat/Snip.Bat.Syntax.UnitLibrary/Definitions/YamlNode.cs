namespace Snip.Bat.Syntax.Definitions;

/// <summary>One node of the YAML subset .sublime-syntax files use: a scalar, a sequence or a mapping.</summary>
/// <param name="Line">The one-based line the node starts on.</param>
public abstract record YamlNode(int Line);
