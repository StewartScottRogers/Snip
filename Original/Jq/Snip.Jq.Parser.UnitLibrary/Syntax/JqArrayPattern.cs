namespace Snip.Jq.Parser.Syntax;

/// <summary>
/// <c>[p0, p1, ...]</c>: each element destructured by the pattern at its index.
/// </summary>
/// <param name="Elements">The element patterns, in index order.</param>
public sealed record JqArrayPattern(IReadOnlyList<JqPattern> Elements) : JqPattern
{
    /// <inheritdoc/>
    public override string ToString() => $"[{string.Join(' ', Elements)}]";
}
