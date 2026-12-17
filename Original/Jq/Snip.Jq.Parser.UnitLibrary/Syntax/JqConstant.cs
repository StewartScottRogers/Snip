namespace Snip.Jq.Parser.Syntax;

/// <summary>
/// A number literal, or <c>true</c>, <c>false</c> or <c>null</c>.
/// </summary>
/// <param name="Kind">What the constant is.</param>
/// <param name="Text">The constant as written in the program.</param>
public sealed record JqConstant(JqConstantKind Kind, string Text) : JqNode
{
    /// <inheritdoc/>
    internal override string? ConstantKind => Kind switch
    {
        JqConstantKind.Number => "number",
        JqConstantKind.Null => "null",
        _ => "boolean",
    };

    /// <inheritdoc/>
    public override string ToString() => Text;
}
