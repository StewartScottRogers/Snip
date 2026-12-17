namespace Snip.Jq.Parser.Syntax;

/// <summary>
/// <c>if condition then then-branch (elif ...)* (else else-branch)? end</c>; an <c>elif</c> is a nested <see cref="JqIf"/> in <see cref="Else"/>.
/// </summary>
/// <param name="Condition">The condition.</param>
/// <param name="Then">The query run where the condition is truthy.</param>
/// <param name="Else">The query run otherwise, or <see langword="null"/> when there is no <c>else</c> (the input, unchanged).</param>
public sealed record JqIf(JqNode Condition, JqNode Then, JqNode? Else) : JqNode
{
    /// <inheritdoc/>
    public override string ToString() => Else is null ? $"(if {Condition} {Then})" : $"(if {Condition} {Then} {Else})";
}
