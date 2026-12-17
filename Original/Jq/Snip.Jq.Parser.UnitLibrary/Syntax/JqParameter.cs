namespace Snip.Jq.Parser.Syntax;

/// <summary>
/// One parameter of a function definition: a filter <c>f</c> or a value <c>$v</c>.
/// </summary>
/// <param name="Name">The parameter's name, without the <c>$</c>.</param>
/// <param name="IsValue">Whether it was written <c>$name</c>, so it is bound as a variable.</param>
public sealed record JqParameter(string Name, bool IsValue)
{
    /// <inheritdoc/>
    public override string ToString() => (IsValue ? "$" : string.Empty) + Name;
}
