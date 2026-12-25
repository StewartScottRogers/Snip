using Snip.Jq.Evaluator.Catalogue;
using Snip.Jq.Evaluator.Paths;
using Snip.Jq.Json.Values;

namespace Snip.Jq.Builtins.Paths;

/// <summary>
/// jq's <c>setpath(path; value)</c> (<c>jv_setpath</c>): a copy of the input with the value at a path replaced, making
/// objects and arrays where the path runs through null.
/// </summary>
internal sealed class JqSetPathBuiltin : JqCancellableBuiltin
{
    /// <inheritdoc/>
    public override string Name => "setpath";

    /// <inheritdoc/>
    public override int Arity => 2;

    /// <inheritdoc/>
    public override JqValue Invoke(JqValue input, IReadOnlyList<JqValue> arguments, CancellationToken cancellation)
    {
        return JqPathEditing.SetPath(input, arguments[0], arguments[1], cancellation);
    }
}
