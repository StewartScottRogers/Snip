namespace Snip.Jq.Evaluator.Engine;

/// <summary>
/// A jq generator as a resumable object a <see cref="JqDriver{T}"/> steps, instead of a nested C# iterator: rather than
/// enumerate a sub-generator and pass its outputs up, a generator hands it to the driver (push), or hands over to it
/// for good (tail), so recursion grows the driver's heap stack, or nothing, never the thread's stack. Making one
/// evaluates nothing: all evaluation, and so every jq error, happens in <see cref="Next"/>.
/// </summary>
/// <typeparam name="T">The kind of output: a value, a value with its tracked path, or a scope.</typeparam>
internal abstract class JqGenerator<T>
{
    /// <summary>Runs to the next step.</summary>
    /// <returns>An output, the end, or a generator for the driver to run.</returns>
    public abstract JqStep<T> Next();

    /// <summary>
    /// Offers this generator a jq error raised by a generator it pushed (<c>try</c>, <c>label</c>), which the driver
    /// has dropped.
    /// </summary>
    /// <returns>The step to take in this generator's place, or null to let the error go on down.</returns>
    public virtual JqStep<T>? Recover(JqError error) => null;
}
