namespace Snip.Jq.Parser.Syntax;

/// <summary>
/// <c>break $label</c>.
/// </summary>
/// <param name="Label">The label's name, without the <c>$</c>.</param>
public sealed record JqBreak(string Label) : JqNode
{
    /// <inheritdoc/>
    public override string ToString() => $"(break {Label})";
}
