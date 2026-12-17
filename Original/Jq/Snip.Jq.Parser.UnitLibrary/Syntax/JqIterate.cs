namespace Snip.Jq.Parser.Syntax;

/// <summary>
/// <c>t[]</c>: every value of the target.
/// </summary>
/// <param name="Target">What is iterated.</param>
/// <param name="Optional">Whether a <c>?</c> follows, so an error yields nothing.</param>
public sealed record JqIterate(JqNode Target, bool Optional) : JqNode
{
    /// <inheritdoc/>
    public override string ToString() => $"(iterate{(Optional ? "?" : string.Empty)} {Target})";
}
