namespace Snip.Bat.Syntax.Definitions;

/// <summary>A YAML scalar: plain, quoted or block, always kept as its text.</summary>
/// <param name="Value">The scalar's text after quotes, escapes and folding are applied.</param>
/// <param name="Line">The one-based line the scalar starts on.</param>
public sealed record YamlScalar(string Value, int Line) : YamlNode(Line);
