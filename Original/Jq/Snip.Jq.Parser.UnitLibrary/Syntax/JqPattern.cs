namespace Snip.Jq.Parser.Syntax;

/// <summary>
/// A destructuring pattern after <c>as</c>.
/// </summary>
public abstract record JqPattern
{
    /// <summary>
    /// Renders the pattern as an S-expression: the form the parser's tests pin.
    /// </summary>
    /// <returns>The pattern as an S-expression.</returns>
    public abstract override string ToString();

    /// <summary>
    /// Renders a list of <c>?//</c> alternatives: one pattern alone, several as <c>(?// a b)</c>.
    /// </summary>
    /// <param name="patterns">The alternatives, in order.</param>
    /// <returns>The alternatives as an S-expression.</returns>
    internal static string Describe(IReadOnlyList<JqPattern> patterns) =>
        patterns.Count == 1 ? patterns[0].ToString() : $"(?//{string.Concat(patterns.Select(pattern => $" {pattern}"))})";
}
