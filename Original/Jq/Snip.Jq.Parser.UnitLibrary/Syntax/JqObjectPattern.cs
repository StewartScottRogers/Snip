namespace Snip.Jq.Parser.Syntax;

/// <summary>
/// <c>{entry, ...}</c>: values of an object destructured by key.
/// </summary>
/// <param name="Entries">The entries, in order.</param>
public sealed record JqObjectPattern(IReadOnlyList<JqObjectPatternEntry> Entries) : JqPattern
{
    /// <inheritdoc/>
    public override string ToString() => $"{{{string.Join(' ', Entries)}}}";
}
