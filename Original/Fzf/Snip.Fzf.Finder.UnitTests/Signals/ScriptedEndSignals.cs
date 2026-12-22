namespace Snip.Fzf.Finder.Signals;

/// <summary>Signals a test raises; a signal nobody watches for ends the process, so raising one then fails.</summary>
internal sealed class ScriptedEndSignals : IFzfEndSignals
{
    private Func<bool>? ignoresInterrupt;
    private Action? onEnd;

    public bool IsWatched => onEnd is not null;

    public void Interrupt()
    {
        if (!ignoresInterrupt!())
        {
            onEnd!();
        }
    }

    public void Terminate() => onEnd!();

    public IDisposable Watch(Func<bool> ignoresInterrupt, Action onEnd)
    {
        this.ignoresInterrupt = ignoresInterrupt;
        this.onEnd = onEnd;
        return new Watching(this);
    }

    private sealed class Watching(ScriptedEndSignals signals) : IDisposable
    {
        public void Dispose() => signals.onEnd = null;
    }
}
