namespace Snip.Jq.Parser.Syntax;

/// <summary>
/// <c>..</c>: a call of <c>recurse</c> with no arguments.
/// </summary>
public sealed record JqRecurseAll : JqNode
{
    /// <inheritdoc/>
    public override string ToString() => "..";
}
