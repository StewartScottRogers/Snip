namespace Snip.Jq.Parser.Syntax;

/// <summary>
/// <c>.</c>: the input, unchanged.
/// </summary>
public sealed record JqIdentity : JqNode
{
    /// <inheritdoc/>
    public override string ToString() => ".";
}
