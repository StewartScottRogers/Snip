namespace Snip.Jq.Parser.Syntax;

/// <summary>
/// <c>reduce source as patterns (init; update)</c>.
/// </summary>
/// <param name="Source">The query whose values are reduced.</param>
/// <param name="Patterns">The destructuring alternatives each value is bound with.</param>
/// <param name="Initial">The initial state.</param>
/// <param name="Update">The query that makes the next state.</param>
public sealed record JqReduce(JqNode Source, IReadOnlyList<JqPattern> Patterns, JqNode Initial, JqNode Update) : JqNode
{
    /// <inheritdoc/>
    public override string ToString() => $"(reduce {Source} {JqPattern.Describe(Patterns)} {Initial} {Update})";
}
