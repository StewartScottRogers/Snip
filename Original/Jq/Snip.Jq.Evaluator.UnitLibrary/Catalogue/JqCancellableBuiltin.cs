using Snip.Jq.Json.Values;

namespace Snip.Jq.Evaluator.Catalogue;

/// <summary>
/// A builtin whose single call may take long, which looks at the run's cancellation as it works. The evaluator looks between calls,
/// so only a builtin whose work grows faster than its input, or that walks into a value, needs this (ADR-0439).
/// </summary>
public abstract class JqCancellableBuiltin : IJqBuiltin
{
    /// <inheritdoc/>
    public abstract string Name { get; }

    /// <inheritdoc/>
    public abstract int Arity { get; }

    /// <inheritdoc/>
    public JqValue Invoke(JqValue input, IReadOnlyList<JqValue> arguments) => Invoke(input, arguments, CancellationToken.None);

    /// <inheritdoc/>
    public abstract JqValue Invoke(JqValue input, IReadOnlyList<JqValue> arguments, CancellationToken cancellation);
}
