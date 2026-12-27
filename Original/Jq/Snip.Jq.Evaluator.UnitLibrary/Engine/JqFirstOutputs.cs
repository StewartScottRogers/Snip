using Snip.Jq.Json.Values;

namespace Snip.Jq.Evaluator.Engine;

/// <summary>
/// Takes the first output of a source and stops the source with a <c>break</c>, as jq's <c>label $out | f | ., break $out</c>
/// does. That is an error a <c>?//</c> in the source recovers from by giving its next alternative, whose first output
/// is then taken too. It has no outputs of its own.
/// </summary>
/// <typeparam name="TSource">The kind of the source's outputs.</typeparam>
/// <typeparam name="T">The kind of output, of which there is none.</typeparam>
/// <param name="source">The source.</param>
/// <param name="breakToken">The error value that stops the source.</param>
/// <param name="take">Takes an output.</param>
/// <param name="end">Runs when the source ends by itself, with no output since it started or last recovered.</param>
internal sealed class JqFirstOutputs<TSource, T>(JqGenerator<TSource> source, JqValue breakToken, Action<TSource> take, Action end) : JqConsumingGenerator<TSource, T>(source)
{
    private bool stopped;

    /// <inheritdoc/>
    public override bool Recover(JqError error, bool isDownstream)
    {
        stopped = JqValueEquality.AreEqual(error.Value, breakToken);
        return stopped;
    }

    /// <inheritdoc/>
    protected override JqStep<T> Consume(TSource value, bool isLast)
    {
        take(value);
        return isLast ? JqStep<T>.Done : JqStep<T>.Raise(new JqError(breakToken));
    }

    /// <inheritdoc/>
    protected override JqStep<T> Finish()
    {
        if (!stopped)
        {
            end();
        }

        return JqStep<T>.Done;
    }
}
