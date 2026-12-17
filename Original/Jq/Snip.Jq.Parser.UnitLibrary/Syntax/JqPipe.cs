namespace Snip.Jq.Parser.Syntax;

/// <summary>
/// <c>left | right</c>.
/// </summary>
/// <param name="Left">The query run first.</param>
/// <param name="Right">The query run on each of its values.</param>
public sealed record JqPipe(JqNode Left, JqNode Right) : JqNode
{
    /// <inheritdoc/>
    public override string ToString() => $"(pipe {Left} {Right})";
}
