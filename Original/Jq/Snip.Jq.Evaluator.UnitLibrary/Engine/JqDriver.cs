namespace Snip.Jq.Evaluator.Engine;

/// <summary>
/// A stack of generators kept on the heap, whatever the kind of their outputs, as a <see cref="JqDriverStack"/> runs it:
/// one stack of drivers holds every driver at work, so a driver never runs another on the thread's stack.
/// </summary>
internal abstract class JqDriver
{
    /// <summary>Gets a value indicating whether no generator is left.</summary>
    public abstract bool IsDone { get; }

    /// <summary>Counts the generator to start with, the first time the driver is run.</summary>
    public abstract void Enter(JqDriverStack stack);

    /// <summary>Runs to the next output, or the end, or a step that needs an output of another driver first.</summary>
    /// <returns>The driver to run before this one goes on; <c>null</c> when this one has its result.</returns>
    public abstract JqDriver? Run(JqDriverStack stack);

    /// <summary>Gets a source of the generator on top, by the order they are offered a jq error in; <c>null</c> after the last.</summary>
    public abstract JqDriver? SourceOfTop(int index);

    /// <summary>Tells the generator on top that one of its sources recovered from a jq error.</summary>
    public abstract void ResumeTopAt(int source);

    /// <summary>Offers a jq error to the generator on top itself.</summary>
    public abstract bool TopRecovers(JqError error, bool isDownstream);

    /// <summary>Drops the generator on top.</summary>
    public abstract void DropTop(JqDriverStack stack);
}
