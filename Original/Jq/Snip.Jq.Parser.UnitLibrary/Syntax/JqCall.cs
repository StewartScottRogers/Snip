namespace Snip.Jq.Parser.Syntax;

/// <summary>
/// <c>name</c> or <c>name(arg; ...)</c>: a call of a function.
/// </summary>
/// <param name="Name">The function's name.</param>
/// <param name="Arguments">The argument queries, in order.</param>
public sealed record JqCall(string Name, IReadOnlyList<JqNode> Arguments) : JqNode
{
    /// <inheritdoc/>
    public override string ToString() => $"(call {Name}{string.Concat(Arguments.Select(argument => $" {argument}"))})";
}
