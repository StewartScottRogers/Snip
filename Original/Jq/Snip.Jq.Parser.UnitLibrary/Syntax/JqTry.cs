namespace Snip.Jq.Parser.Syntax;

/// <summary>
/// <c>try body catch handler</c>, <c>try body</c> or <c>body?</c>.
/// </summary>
/// <param name="Body">The query whose errors are caught.</param>
/// <param name="Handler">The query run on the error message, or <see langword="null"/> when an error yields nothing.</param>
public sealed record JqTry(JqNode Body, JqNode? Handler) : JqNode
{
    /// <inheritdoc/>
    public override string ToString() => Handler is null ? $"(try {Body})" : $"(try {Body} {Handler})";
}
