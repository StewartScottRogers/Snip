namespace Snip.Jq.Evaluator.Engine;

/// <summary>
/// A generator over a C# sequence, made when it first runs: for a node whose outputs need no jq filter run between them
/// (<c>.[]</c>, <c>..</c>, <c>range</c>'s counting, <c>inputs</c>). It never recovers a jq error raised downstream, so a sequence
/// that runs a filter lazily, which may hold a <c>?//</c>, must be built from the other generators instead.
/// </summary>
/// <typeparam name="T">The kind of output.</typeparam>
/// <param name="make">Makes the sequence.</param>
internal sealed class JqEnumeratedOutputs<T>(Func<IEnumerable<T>> make) : JqGenerator<T>
{
    private IEnumerator<T>? outputs;

    /// <inheritdoc/>
    public override JqStep<T> Next()
    {
        outputs ??= make().GetEnumerator();
        return outputs.MoveNext() ? JqStep<T>.Yield(outputs.Current) : JqStep<T>.Done;
    }
}
