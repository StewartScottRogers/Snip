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
    /// Offers this generator a jq error, as jq unwinds its fork stack through it. A generator that runs sources on
    /// drivers of their own offers them the error, since what it raised or pushed consumed their outputs.
    /// </summary>
    /// <param name="error">The error.</param>
    /// <param name="isDownstream">
    /// Whether whatever consumed one of this generator's outputs raised the error, rather than this generator itself
    /// or one it pushed.
    /// </param>
    /// <returns>Whether this generator recovered, so that <see cref="Next"/> goes on from there; if not, it is dropped.</returns>
    public virtual bool Recover(JqError error, bool isDownstream) => false;
}
