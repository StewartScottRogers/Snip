using Snip.Jq.Evaluator.Catalogue;
using Snip.Jq.Json.Values;

namespace Snip.Jq.Evaluator.Core;

/// <summary>
/// One of the functions behind jq's binary operators (<c>_plus</c>, <c>_minus</c>, <c>_multiply</c>, <c>_divide</c>,
/// <c>_mod</c>, <c>_equal</c>, <c>_notequal</c>, <c>_less</c>, <c>_lesseq</c>, <c>_greater</c>, <c>_greatereq</c>),
/// callable by name as <c>_plus(a; b)</c>; the input is ignored.
/// </summary>
/// <param name="name">The function's name.</param>
/// <param name="operation">The operator applied to the two arguments.</param>
internal sealed class JqOperatorBuiltin(string name, Func<JqValue, JqValue, CancellationToken, JqValue> operation) : JqCancellableBuiltin
{
    /// <inheritdoc/>
    public override string Name => name;

    /// <inheritdoc/>
    public override int Arity => 2;

    /// <inheritdoc/>
    public override JqValue Invoke(JqValue input, IReadOnlyList<JqValue> arguments, CancellationToken cancellation) => operation(arguments[0], arguments[1], cancellation);
}
