namespace Snip.Jq.Evaluator.Engine;

/// <summary>
/// jq's <c>try body catch handler</c>: the body's outputs until it raises a jq error, then the handler's outputs for
/// that error in place of this generator. An error raised by whatever consumes the body's outputs is not caught,
/// except by a <c>?//</c> alternative, which gives way to the next one on that error too, as in jq-1.8.2.
/// </summary>
/// <typeparam name="T">The kind of output.</typeparam>
/// <param name="body">The body.</param>
/// <param name="handler">Makes the handler's generator for an error.</param>
/// <param name="catchesDownstream">Whether errors raised by whatever consumes the body's outputs are caught too.</param>
internal sealed class JqCatchingGenerator<T>(JqGenerator<T> body, Func<JqError, JqGenerator<T>> handler, bool catchesDownstream) : JqGenerator<T>
{
    private bool bodyStarted;
    private JqError? caught;

    /// <inheritdoc/>
    public override JqStep<T> Next()
    {
        if (caught is not null)
        {
            return JqStep<T>.Tail(handler(caught));
        }

        if (bodyStarted)
        {
            return JqStep<T>.Done;
        }

        bodyStarted = true;
        return JqStep<T>.Push(body);
    }

    /// <inheritdoc/>
    public override bool Recover(JqError error, bool isDownstream)
    {
        if (isDownstream && !catchesDownstream)
        {
            return false;
        }

        caught = error;
        return true;
    }
}
