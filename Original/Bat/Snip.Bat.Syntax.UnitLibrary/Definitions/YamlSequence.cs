namespace Snip.Bat.Syntax.Definitions;

/// <summary>A YAML sequence, block (<c>- item</c>) or flow (<c>[a, b]</c>).</summary>
/// <param name="Items">The items in document order.</param>
/// <param name="Line">The one-based line the sequence starts on.</param>
public sealed record YamlSequence(IReadOnlyList<YamlNode> Items, int Line) : YamlNode(Line);
