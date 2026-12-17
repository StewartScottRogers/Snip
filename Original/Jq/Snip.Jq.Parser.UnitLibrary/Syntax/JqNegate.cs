namespace Snip.Jq.Parser.Syntax;

/// <summary>
/// <c>-term</c>: a call of <c>_negate</c> on the term's values.
/// </summary>
/// <param name="Operand">The negated term.</param>
public sealed record JqNegate(JqNode Operand) : JqNode
{
    /// <inheritdoc/>
    public override string ToString() => $"(negate {Operand})";
}
