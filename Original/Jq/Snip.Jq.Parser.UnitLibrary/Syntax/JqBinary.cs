namespace Snip.Jq.Parser.Syntax;

/// <summary>
/// <c>left op right</c> for an arithmetic, comparison, logical or alternative operator.
/// </summary>
/// <param name="Operator">The operator.</param>
/// <param name="Left">The left operand.</param>
/// <param name="Right">The right operand.</param>
public sealed record JqBinary(JqBinaryOperator Operator, JqNode Left, JqNode Right) : JqNode
{
    private static readonly string[] Symbols = ["//", "or", "and", "+", "-", "*", "/", "%", "==", "!=", "<", ">", "<=", ">="];

    /// <inheritdoc/>
    public override string ToString() => $"({Symbols[(int)Operator]} {Left} {Right})";
}
