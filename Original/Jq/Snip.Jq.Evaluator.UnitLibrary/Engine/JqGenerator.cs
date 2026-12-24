namespace Snip.Jq.Evaluator.Engine;

/// <summary>
/// A jq generator as a resumable object a <see cref="JqDriver{T}"/> steps, instead of a nested C# iterator: rather than
/// enumerate a sub-generator and pass its outputs up, a generator hands it to the driver (push), hands over to it for
/// good (tail), or asks for the next output of a source it consumes (await), so recursion grows the heap, or nothing,
/// never the thread's stack. Making one evaluates nothing: all evaluation, and so every jq error, happens in <see cref="Next"/>.
/// </summary>
/// <typeparam name="T">The kind of output: a value, a value with its tracked path, or a scope.</typeparam>
internal abstract class JqGenerator<T>
{
    /// <summary>Runs to the next step.</summary>
    /// <returns>An output, the end, an error, or a generator or driver to run.</returns>
    public abstract JqStep<T> Next();

    /// <summary>
    /// Gets a source this generator runs on a driver of its own. Each is offered a jq error before this generator is, since
    /// what this one raised or pushed consumed their outputs, as jq unwinds its fork stack.
    /// </summary>
    /// <param name="index">The source, the one to be offered an error first being 0.</param>
    /// <returns>The source's driver; <c>null</c> after the last.</returns>
    public virtual JqDriver? Source(int index) => null;

    /// <summary>Tells this generator that a source recovered from a jq error, so that <see cref="Next"/> goes on with its outputs.</summary>
    /// <param name="source">The index <see cref="Source"/> gave it for.</param>
    public virtual void ResumeAt(int source)
    {
    }

    /// <summary>Offers this generator a jq error none of its sources recovered from.</summary>
    /// <param name="error">The error.</param>
    /// <param name="isDownstream">
    /// Whether whatever consumed one of this generator's outputs raised the error, rather than this generator itself
    /// or one it pushed.
    /// </param>
    /// <returns>Whether this generator recovered, so that <see cref="Next"/> goes on from there; if not, it is dropped.</returns>
    public virtual bool Recover(JqError error, bool isDownstream) => false;
}
