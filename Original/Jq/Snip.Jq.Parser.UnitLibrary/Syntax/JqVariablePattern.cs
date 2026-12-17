namespace Snip.Jq.Parser.Syntax;

/// <summary>
/// <c>$name</c>: the whole value bound to a variable.
/// </summary>
/// <param name="Name">The variable's name, without the <c>$</c>.</param>
public sealed record JqVariablePattern(string Name) : JqPattern
{
    /// <inheritdoc/>
    public override string ToString() => "$" + Name;
}
