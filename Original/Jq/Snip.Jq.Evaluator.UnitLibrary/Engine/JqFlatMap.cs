namespace Snip.Jq.Evaluator.Engine;

/// <summary>
/// jq's <c>a | b</c> and every node shaped like it (<c>if</c>, a call's argument bindings, <c>as</c>): for each output
/// of a source, every output of the generator made from it. The generator made from its last output replaces this
/// one, which is how a call in tail position runs in constant space.
/// </summary>
/// <typeparam name="TSource">The kind of the source's outputs.</typeparam>
/// <typeparam name="T">The kind of output.</typeparam>
/// <param name="source">The source.</param>
/// <param name="body">Makes the generator for one output of the source.</param>
internal sealed class JqFlatMap<TSource, T>(JqGenerator<TSource> source, Func<TSource, JqGenerator<T>> body) : JqConsumingGenerator<TSource, T>(source)
{
    /// <inheritdoc/>
    protected override JqStep<T> Consume(TSource value, bool isLast) => JqStep<T>.Run(body(value), isLast);
}
