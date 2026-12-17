namespace Snip.Jq.Parser.Syntax;

/// <summary>
/// <c>left, right</c>: the values of both.
/// </summary>
/// <param name="Left">The query whose values come first.</param>
/// <param name="Right">The query whose values follow.</param>
public sealed record JqComma(JqNode Left, JqNode Right) : JqNode
{
    /// <inheritdoc/>
    public override string ToString() => $"(comma {Left} {Right})";
}
