using Snip.Jq.Json.Values;

namespace Snip.Jq.Evaluator.Engine;

/// <summary>jq's <c>break $name</c>: raises the error value of its label, which the <c>label</c> ends on.</summary>
/// <typeparam name="T">The kind of output, of which there is none.</typeparam>
/// <param name="token">The error value the label's <c>break</c> raises.</param>
internal sealed class JqBreakGenerator<T>(JqValue token) : JqGenerator<T>
{
    /// <inheritdoc/>
    public override JqStep<T> Next() => JqStep<T>.Raise(new JqError(token));
}
