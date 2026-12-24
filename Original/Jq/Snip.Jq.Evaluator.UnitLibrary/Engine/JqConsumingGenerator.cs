namespace Snip.Jq.Evaluator.Engine;

/// <summary>
/// A generator that consumes the outputs of one source, which runs on a driver of its own: it awaits each output, and
/// what it does with one, and at the end, is its own.
/// </summary>
/// <typeparam name="TSource">The kind of the source's outputs.</typeparam>
/// <typeparam name="T">The kind of output.</typeparam>
/// <param name="source">The source.</param>
internal abstract class JqConsumingGenerator<TSource, T>(JqGenerator<TSource> source) : JqGenerator<T>
{
    private readonly JqDriver<TSource> sources = new(source);

    /// <inheritdoc/>
    public sealed override JqStep<T> Next()
    {
        if (!sources.HasResult)
        {
            return JqStep<T>.Await(sources);
        }

        return sources.TryTake(out TSource? value, out bool isLast) ? Consume(value, isLast) : Finish();
    }

    /// <inheritdoc/>
    public sealed override JqDriver? Source(int index) => index == 0 ? sources : null;

    /// <summary>Gets the step that follows an output of the source.</summary>
    /// <param name="value">The output.</param>
    /// <param name="isLast">Whether the source is known to have no output after it.</param>
    protected abstract JqStep<T> Consume(TSource value, bool isLast);

    /// <summary>Gets the step that follows the source's end: the end, unless overridden.</summary>
    protected virtual JqStep<T> Finish() => JqStep<T>.Done;

    /// <summary>Gets the step that asks for the source's next output.</summary>
    protected JqStep<T> AwaitNext() => JqStep<T>.Await(sources);
}
