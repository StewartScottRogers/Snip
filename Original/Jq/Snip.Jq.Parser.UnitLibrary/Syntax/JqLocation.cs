namespace Snip.Jq.Parser.Syntax;

/// <summary>
/// <c>$__loc__</c>: an object of the program's file name and this line.
/// </summary>
/// <param name="Line">The 1-based line <c>$__loc__</c> is written on.</param>
public sealed record JqLocation(int Line) : JqNode
{
    /// <inheritdoc/>
    public override string ToString() => $"(loc {Line})";
}
