using Snip.Jq.Evaluator.Catalogue;
using Snip.Jq.Json.Values;

namespace Snip.Jq.Evaluator.Core;

/// <summary>
/// jq's <c>unique</c>: an array sorted, with each value once.
/// </summary>
internal sealed class JqUniqueBuiltin : IJqBuiltin
{
    /// <inheritdoc/>
    public string Name => "unique";

    /// <inheritdoc/>
    public int Arity => 0;

    /// <inheritdoc/>
    public JqValue Invoke(JqValue input, IReadOnlyList<JqValue> arguments) => input is JqArray
        ? JqSorting.Unique(input, input)
        : throw JqTypeErrors.For(input, "cannot be sorted, as it is not an array");
}
