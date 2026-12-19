namespace Snip.Jq.Evaluator.Engine;

/// <summary>
/// A generator over a C# sequence, made when it first runs: for a node that runs no jq recursion of its own
/// (<c>reduce</c>, <c>foreach</c>, object construction), whose sub-generators each run on a driver of their own.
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
