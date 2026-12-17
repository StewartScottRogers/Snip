namespace Snip.Jq.Parser.Syntax;

/// <summary>
/// <c>label $name | body</c>.
/// </summary>
/// <param name="Name">The label's name, without the <c>$</c>.</param>
/// <param name="Body">The query a <c>break</c> leaves.</param>
public sealed record JqLabel(string Name, JqNode Body) : JqNode
{
    /// <inheritdoc/>
    public override string ToString() => $"(label {Name} {Body})";
}
