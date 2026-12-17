namespace Snip.Jq.Parser.Syntax;

/// <summary>
/// One key and value of an object construction. Shorthands are expanded: <c>{a}</c> is
/// key <c>"a"</c> with value <c>.a</c>, <c>{$x}</c> is key <c>"x"</c> with value <c>$x</c>.
/// </summary>
/// <param name="Key">The key's query.</param>
/// <param name="Value">The value's query, or <see langword="null"/> for a string key on its own
/// (<c>{"a"}</c>, <c>{"\(x)"}</c>), whose value is the input indexed by the key.</param>
public sealed record JqObjectEntry(JqNode Key, JqNode? Value)
{
    /// <inheritdoc/>
    public override string ToString() => Value is null ? $"({Key})" : $"({Key} {Value})";
}
