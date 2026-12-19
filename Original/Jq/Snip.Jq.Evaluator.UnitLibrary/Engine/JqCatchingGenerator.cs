namespace Snip.Jq.Evaluator.Engine;

/// <summary>
/// jq's <c>try body catch handler</c>: the body's outputs until it raises a jq error, then the handler's outputs for
/// that error in place of this generator. The body's outputs leave the driver as they are made, so an error raised
/// by whatever consumes them is never offered here, as in jq-1.8.2.
/// </summary>
/// <typeparam name="T">The kind of output.</typeparam>
/// <param name="body">The body.</param>
/// <param name="handler">Makes the handler's generator for an error.</param>
internal sealed class JqCatchingGenerator<T>(JqGenerator<T> body, Func<JqError, JqGenerator<T>> handler) : JqGenerator<T>
{
    private bool bodyStarted;

    /// <inheritdoc/>
    public override JqStep<T> Next()
    {
        if (bodyStarted)
        {
            return JqStep<T>.Done;
        }

        bodyStarted = true;
        return JqStep<T>.Push(body);
    }

    /// <inheritdoc/>
    public override JqStep<T>? Recover(JqError error) => JqStep<T>.Tail(handler(error));
}
