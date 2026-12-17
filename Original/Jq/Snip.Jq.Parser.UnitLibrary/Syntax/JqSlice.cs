namespace Snip.Jq.Parser.Syntax;

/// <summary>
/// <c>t[from:to]</c>, <c>t[from:]</c> or <c>t[:to]</c>: a slice of the target.
/// </summary>
/// <param name="Target">What is sliced.</param>
/// <param name="From">Where the slice starts, or <see langword="null"/> when it is left out.</param>
/// <param name="To">Where the slice ends, or <see langword="null"/> when it is left out.</param>
/// <param name="Optional">Whether a <c>?</c> follows, so an error yields nothing.</param>
public sealed record JqSlice(JqNode Target, JqNode? From, JqNode? To, bool Optional) : JqNode
{
    /// <inheritdoc/>
    public override string ToString() =>
        $"(slice{(Optional ? "?" : string.Empty)} {Target} {From?.ToString() ?? "_"} {To?.ToString() ?? "_"})";
}
