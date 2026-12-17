namespace Snip.Jq.Parser.Syntax;

/// <summary>
/// <c>.a</c>, <c>."a"</c>, <c>.[q]</c> or <c>t[q]</c>: the target indexed by a key.
/// </summary>
/// <param name="Target">What is indexed.</param>
/// <param name="Key">The key or array index.</param>
/// <param name="Optional">Whether a <c>?</c> follows, so an error yields nothing.</param>
public sealed record JqIndex(JqNode Target, JqNode Key, bool Optional) : JqNode
{
    /// <inheritdoc/>
    public override string ToString() => $"(index{(Optional ? "?" : string.Empty)} {Target} {Key})";
}
