namespace Snip.Jq.Parser.Syntax;

/// <summary>
/// One entry of an object pattern: <c>$name</c>, <c>$name: p</c>, <c>key: p</c>, <c>"key": p</c> or <c>(query): p</c>.
/// </summary>
/// <param name="Key">The key whose value is destructured.</param>
/// <param name="Variable">The variable the value is bound to (<c>$name</c> forms), or <see langword="null"/>.</param>
/// <param name="Value">The pattern the value is destructured by, or <see langword="null"/> for <c>$name</c> alone.</param>
public sealed record JqObjectPatternEntry(JqNode Key, string? Variable, JqPattern? Value)
{
    /// <inheritdoc/>
    public override string ToString() =>
        $"({Key}{(Variable is null ? string.Empty : " $" + Variable)}{(Value is null ? string.Empty : $" {Value}")})";
}
