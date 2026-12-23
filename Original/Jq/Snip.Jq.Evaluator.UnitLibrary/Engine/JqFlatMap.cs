namespace Snip.Jq.Evaluator.Engine;

/// <summary>
/// jq's <c>a | b</c> and every node shaped like it (<c>if</c>, a call's argument bindings, <c>as</c>): for each output
/// of a source, every output of the generator made from it. The source runs on a driver of its own; the generator
/// made from its last output replaces this one, which is how a call in tail position runs in constant stack.
/// </summary>
/// <typeparam name="TSource">The kind of the source's outputs.</typeparam>
/// <typeparam name="T">The kind of output.</typeparam>
/// <param name="source">The source.</param>
/// <param name="body">Makes the generator for one output of the source.</param>
internal sealed class JqFlatMap<TSource, T>(JqGenerator<TSource> source, Func<TSource, JqGenerator<T>> body) : JqGenerator<T>
{
    private readonly JqDriver<TSource> sources = new(source);

    /// <inheritdoc/>
    public override JqStep<T> Next()
    {
        return sources.TryNext(out TSource? value, out bool isLast) ? JqStep<T>.Run(body(value), isLast) : JqStep<T>.Done;
    }

    /// <inheritdoc/>
    public override bool Recover(JqError error, bool isDownstream) => sources.RecoverDownstream(error);
}
