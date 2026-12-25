namespace Snip.Jq.Evaluator.Engine;

/// <summary>
/// One output for each output of a source, converted (<c>-a</c>, an operator over its operands' combinations, a C
/// builtin over its arguments'). The last output stays the last.
/// </summary>
/// <typeparam name="TSource">The kind of the source's outputs.</typeparam>
/// <typeparam name="T">The kind of output.</typeparam>
/// <param name="source">The source.</param>
/// <param name="convert">Converts one output of the source.</param>
internal sealed class JqMappedOutputs<TSource, T>(JqGenerator<TSource> source, Func<TSource, T> convert) : JqConsumingGenerator<TSource, T>(source)
{
    /// <inheritdoc/>
    protected override JqStep<T> Consume(TSource value, bool isLast) => JqStep<T>.Yield(convert(value), isLast);
}
