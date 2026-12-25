using Snip.Jq.Evaluator.Catalogue;
using Snip.Jq.Evaluator.Paths;
using Snip.Jq.Json.Values;

namespace Snip.Jq.Builtins.Paths;

/// <summary>
/// jq's <c>delpaths(paths)</c> (<c>jv_delpaths</c>): a copy of the input without the values at an array of paths,
/// deleted longest path first; deleting the empty path gives null.
/// </summary>
internal sealed class JqDelPathsBuiltin : JqCancellableBuiltin
{
    /// <inheritdoc/>
    public override string Name => "delpaths";

    /// <inheritdoc/>
    public override int Arity => 1;

    /// <inheritdoc/>
    public override JqValue Invoke(JqValue input, IReadOnlyList<JqValue> arguments, CancellationToken cancellation)
    {
        return JqPathEditing.DeletePaths(input, arguments[0], cancellation);
    }
}
