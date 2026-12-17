namespace Snip.Jq.Parser.Syntax;

/// <summary>
/// <c>[query]</c> or <c>[]</c>: an array of the query's values.
/// </summary>
/// <param name="Content">The query collected, or <see langword="null"/> for <c>[]</c>.</param>
public sealed record JqArray(JqNode? Content) : JqNode
{
    /// <inheritdoc/>
    internal override string? ConstantKind => Content is null || IsConstantList(Content) ? "array" : null;

    /// <inheritdoc/>
    public override string ToString() => Content is null ? "(array)" : $"(array {Content})";

    private static bool IsConstantList(JqNode node) => node is JqComma comma
        ? IsConstantList(comma.Left) && IsConstantList(comma.Right)
        : node.ConstantKind is not null;
}
