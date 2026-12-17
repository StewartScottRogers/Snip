namespace Snip.Jq.Parser.Syntax;

/// <summary>
/// <c>def ...; body</c>: a function definition and the query it is visible in.
/// </summary>
/// <param name="Definition">The function defined.</param>
/// <param name="Body">The query that follows the definition.</param>
public sealed record JqFunctionScope(JqFunctionDefinition Definition, JqNode Body) : JqNode
{
    /// <inheritdoc/>
    public override string ToString() => $"(with {Definition} {Body})";
}
