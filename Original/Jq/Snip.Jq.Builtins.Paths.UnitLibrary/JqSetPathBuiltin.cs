using Snip.Jq.Evaluator.Catalogue;
using Snip.Jq.Evaluator.Paths;
using Snip.Jq.Json.Values;

namespace Snip.Jq.Builtins.Paths;

/// <summary>
/// jq's <c>setpath(path; value)</c> (<c>jv_setpath</c>): a copy of the input with the value at a path replaced, making
/// objects and arrays where the path runs through null.
/// </summary>
internal sealed class JqSetPathBuiltin : IJqBuiltin
{
    /// <inheritdoc/>
    public string Name => "setpath";

    /// <inheritdoc/>
    public int Arity => 2;

    /// <inheritdoc/>
    public JqValue Invoke(JqValue input, IReadOnlyList<JqValue> arguments)
    {
        return JqPathEditing.SetPath(input, arguments[0], arguments[1]);
    }
}
