namespace Snip.Jq.Parser.Syntax;

/// <summary>
/// <c>source as patterns | body</c>: each value of the source destructured into variables.
/// </summary>
/// <param name="Source">The query whose values are bound.</param>
/// <param name="Patterns">The destructuring alternatives (<c>?//</c>), in order.</param>
/// <param name="Body">The query run with the variables bound.</param>
public sealed record JqBind(JqNode Source, IReadOnlyList<JqPattern> Patterns, JqNode Body) : JqNode
{
    /// <inheritdoc/>
    public override string ToString() => $"(as {Source} {JqPattern.Describe(Patterns)} {Body})";
}
