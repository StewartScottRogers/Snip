namespace Snip.Jq.Evaluator.Engine;

/// <summary>A generator with exactly one output, computed when it runs (and so raising its error then).</summary>
/// <typeparam name="T">The kind of output.</typeparam>
/// <param name="compute">Computes the output.</param>
internal sealed class JqComputedOutput<T>(Func<T> compute) : JqGenerator<T>
{
    /// <inheritdoc/>
    public override JqStep<T> Next() => JqStep<T>.YieldLast(compute());
}
