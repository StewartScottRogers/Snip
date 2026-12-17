namespace Snip.Jq.Parser.Syntax;

/// <summary>
/// <c>def name: body;</c> or <c>def name(params): body;</c>.
/// </summary>
/// <param name="Name">The function's name.</param>
/// <param name="Parameters">The parameters, in order.</param>
/// <param name="Body">The function's body.</param>
public sealed record JqFunctionDefinition(string Name, IReadOnlyList<JqParameter> Parameters, JqNode Body) : JqNode
{
    /// <inheritdoc/>
    public override string ToString() => Parameters.Count == 0
        ? $"(def {Name} {Body})"
        : $"(def {Name} ({string.Join(' ', Parameters)}) {Body})";
}
