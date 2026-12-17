namespace Snip.Jq.Parser.Syntax;

/// <summary>
/// <c>foreach source as patterns (init; update; extract)</c>, the extract optional.
/// </summary>
/// <param name="Source">The query whose values are folded.</param>
/// <param name="Patterns">The destructuring alternatives each value is bound with.</param>
/// <param name="Initial">The initial state.</param>
/// <param name="Update">The query that makes the next state.</param>
/// <param name="Extract">The query run on each state, or <see langword="null"/> when it is left out.</param>
public sealed record JqForeach(JqNode Source, IReadOnlyList<JqPattern> Patterns, JqNode Initial, JqNode Update, JqNode? Extract) : JqNode
{
    /// <inheritdoc/>
    public override string ToString() =>
        $"(foreach {Source} {JqPattern.Describe(Patterns)} {Initial} {Update}{(Extract is null ? string.Empty : $" {Extract}")})";
}
