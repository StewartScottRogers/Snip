namespace Snip.Fzf.Source.Commands;

/// <summary>Stands in for a command's temporary files and counts how often they are deleted.</summary>
internal sealed class DisposalProbe : IDisposable
{
    private int disposals;

    public int Disposals => Volatile.Read(ref disposals);

    public void Dispose() => Interlocked.Increment(ref disposals);
}
