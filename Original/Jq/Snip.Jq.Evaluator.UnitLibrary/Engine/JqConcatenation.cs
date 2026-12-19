namespace Snip.Jq.Evaluator.Engine;

/// <summary>jq's <c>a, b</c>: every output of the first generator, then the second's, which replaces this one.</summary>
/// <typeparam name="T">The kind of output.</typeparam>
/// <param name="first">The first generator.</param>
/// <param name="second">Makes the second generator, once the first is done.</param>
internal sealed class JqConcatenation<T>(JqGenerator<T> first, Func<JqGenerator<T>> second) : JqGenerator<T>
{
    private bool firstStarted;

    /// <inheritdoc/>
    public override JqStep<T> Next()
    {
        if (firstStarted)
        {
            return JqStep<T>.Tail(second());
        }

        firstStarted = true;
        return JqStep<T>.Push(first);
    }
}
