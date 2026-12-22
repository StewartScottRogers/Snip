namespace Snip.Fzf.Finder.Signals;

/// <summary>The signals that ask the finder to end.</summary>
internal interface IFzfEndSignals
{
    /// <summary>Takes the signals' default action away, which is to end the process, and calls back instead.</summary>
    /// <param name="ignoresInterrupt">Asked on an interrupt, on any thread: true to go on as if there was none.</param>
    /// <param name="onEnd">Called on any thread for every other signal.</param>
    /// <returns>The watch; dispose it to give the signals their default action back.</returns>
    IDisposable Watch(Func<bool> ignoresInterrupt, Action onEnd);
}
