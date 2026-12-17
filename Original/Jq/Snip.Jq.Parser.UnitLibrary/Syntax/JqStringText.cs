namespace Snip.Jq.Parser.Syntax;

/// <summary>
/// A run of literal text inside a string, its escapes decoded.
/// </summary>
/// <param name="Value">The decoded text.</param>
public sealed record JqStringText(string Value) : JqNode
{
    /// <inheritdoc/>
    public override string ToString() => "\"" + Value.Replace("\\", "\\\\", StringComparison.Ordinal).Replace("\"", "\\\"", StringComparison.Ordinal) + "\"";
}
