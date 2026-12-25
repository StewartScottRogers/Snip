namespace Snip.Jq.Evaluator.Engine;

/// <summary>
/// Runs a source to its end, taking each output, and then gives the outputs of a generator made from what was taken:
/// <c>[f]</c>, <c>last(f)</c>, <c>reduce</c>, and the updates of an assignment.
/// </summary>
/// <typeparam name="TSource">The kind of the source's outputs.</typeparam>
/// <typeparam name="T">The kind of output.</typeparam>
/// <param name="source">The source.</param>
/// <param name="take">Takes one output of the source.</param>
/// <param name="finish">Makes the generator of the outputs, once the source has ended.</param>
internal sealed class JqDrainedOutputs<TSource, T>(JqGenerator<TSource> source, Action<TSource> take, Func<JqGenerator<T>> finish) : JqConsumingGenerator<TSource, T>(source)
{
    /// <inheritdoc/>
    protected override JqStep<T> Consume(TSource value, bool isLast)
    {
        take(value);
        return AwaitNext();
    }

    /// <inheritdoc/>
    protected override JqStep<T> Finish() => JqStep<T>.Tail(finish());
}
