using Snip.Jq.Json.Values;

namespace Snip.Jq.Evaluator.Engine;

/// <summary>
/// jq's <c>label $name | body</c>: the body's outputs until it raises the label's own break error, which ends this
/// generator; any other error, and any error raised by whatever consumes the outputs, goes on down.
/// </summary>
/// <typeparam name="T">The kind of output.</typeparam>
/// <param name="body">The body.</param>
/// <param name="token">The error value the label's <c>break</c> raises.</param>
internal sealed class JqBreakableGenerator<T>(JqGenerator<T> body, JqValue token) : JqGenerator<T>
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
    public override bool Recover(JqError error, bool isDownstream) => !isDownstream && JqValueEquality.AreEqual(error.Value, token);
}
