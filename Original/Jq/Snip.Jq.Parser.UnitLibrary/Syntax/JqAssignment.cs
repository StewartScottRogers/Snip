namespace Snip.Jq.Parser.Syntax;

/// <summary>
/// <c>target op value</c> for an assignment or update operator.
/// </summary>
/// <param name="Operator">The operator.</param>
/// <param name="Target">The paths assigned to.</param>
/// <param name="Value">The value or update query.</param>
public sealed record JqAssignment(JqAssignmentOperator Operator, JqNode Target, JqNode Value) : JqNode
{
    private static readonly string[] Symbols = ["=", "|=", "+=", "-=", "*=", "/=", "%=", "//="];

    /// <inheritdoc/>
    public override string ToString() => $"({Symbols[(int)Operator]} {Target} {Value})";
}
