namespace Snip.Jq.Evaluator.Engine;

/// <summary>A generator made only when it first runs, for one whose making looks things up or numbers a label.</summary>
/// <typeparam name="T">The kind of output.</typeparam>
/// <param name="make">Makes the generator.</param>
internal sealed class JqDeferredGenerator<T>(Func<JqGenerator<T>> make) : JqGenerator<T>
{
    /// <inheritdoc/>
    public override JqStep<T> Next() => JqStep<T>.Tail(make());
}
