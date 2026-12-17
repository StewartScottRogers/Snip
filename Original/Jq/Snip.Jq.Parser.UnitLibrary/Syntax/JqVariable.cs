namespace Snip.Jq.Parser.Syntax;

/// <summary>
/// <c>$name</c>, or jq's private <c>$$$$name</c>, which loads the variable and sets it to null.
/// </summary>
/// <param name="Name">The variable's name, without the <c>$</c>.</param>
/// <param name="LoadsAndNulls">Whether it was written <c>$$$$name</c>.</param>
public sealed record JqVariable(string Name, bool LoadsAndNulls) : JqNode
{
    /// <inheritdoc/>
    public override string ToString() => (LoadsAndNulls ? "$$$$" : "$") + Name;
}
