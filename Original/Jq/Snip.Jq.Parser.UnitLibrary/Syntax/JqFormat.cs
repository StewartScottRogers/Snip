namespace Snip.Jq.Parser.Syntax;

/// <summary>
/// A bare format such as <c>@base64</c>: the input formatted.
/// </summary>
/// <param name="Name">The format's name, without the <c>@</c>.</param>
public sealed record JqFormat(string Name) : JqNode
{
    /// <inheritdoc/>
    public override string ToString() => "@" + Name;
}
