using Snip.Fzf.Terminal.Model;

namespace Snip.Fzf.Finder.Suspend;

/// <summary>Job control that stops nothing: it notes what the terminal had got when the finder asked to be stopped, and continues it when told.</summary>
internal sealed class ScriptedJobControl(ScriptedTerminal terminal) : IFzfJobControl
{
    private Action? onContinued;

    public int Stops { get; private set; }

    public bool WasRaw { get; private set; }

    /// <summary>Gets how many writes there were at the last stop.</summary>
    public int WritesAtStop { get; private set; }

    public bool IsWatched => onContinued is not null;

    /// <summary>Gets or sets a value indicating whether the shell continues the finder before <see cref="Stop"/> returns, as it does unless the signal is late.</summary>
    public bool ContinuesAtOnce { get; set; } = true;

    public void Stop()
    {
        WasRaw = terminal.IsRawMode;
        WritesAtStop = terminal.Writes.Count;
        Stops++;
        if (ContinuesAtOnce)
        {
            Continue();
        }
    }

    public void Continue() => onContinued!();

    public IDisposable WatchContinue(Action onContinued)
    {
        this.onContinued = onContinued;
        return new Watch(this);
    }

    private sealed class Watch(ScriptedJobControl jobs) : IDisposable
    {
        public void Dispose() => jobs.onContinued = null;
    }
}
