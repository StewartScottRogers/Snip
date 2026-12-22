namespace Snip.Fzf.Finder.Suspend;

/// <summary>The shell's job control as the finder needs it.</summary>
internal interface IFzfJobControl
{
    /// <summary>Stops every process of the finder's process group, the finder too, until the shell continues them.</summary>
    void Stop();

    /// <summary>Calls <paramref name="onContinued"/>, on any thread, each time the finder is continued after a stop.</summary>
    /// <param name="onContinued">What to call.</param>
    /// <returns>The watch; dispose it to end it.</returns>
    IDisposable WatchContinue(Action onContinued);
}
