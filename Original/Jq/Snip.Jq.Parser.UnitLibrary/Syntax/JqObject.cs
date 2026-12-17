namespace Snip.Jq.Parser.Syntax;

/// <summary>
/// <c>{...}</c>: an object construction.
/// </summary>
/// <param name="Entries">The keys and values, in order.</param>
public sealed record JqObject(IReadOnlyList<JqObjectEntry> Entries) : JqNode
{
    /// <inheritdoc/>
    internal override string? ConstantKind => Entries.All(IsConstantEntry) ? "object" : null;

    /// <inheritdoc/>
    public override string ToString() => $"(object{string.Concat(Entries.Select(entry => $" {entry}"))})";

    private static bool IsConstantEntry(JqObjectEntry entry) =>
        entry.Key.ConstantKind == "string" && entry.Value?.ConstantKind is not null;
}
