using Snip.Gdu.Scanner;

namespace Snip.Gdu.Tui.Loading;

/// <summary>
/// The scan's filter with two more duties: it counts what is kept, and once stopped it keeps nothing more, so the scan
/// soon ends. Unlike gdu, which keeps a directory it had found but not read as an empty one, that directory is not in the tree.
/// </summary>
/// <param name="inner">Which entries to keep.</param>
/// <param name="roots">The absolute paths scanned, in order.</param>
internal sealed class ScanProgressFilter(IScanFilter inner, IReadOnlyList<string> roots) : IScanFilter
{
    private long itemCount;
    private long diskUsage;
    private readonly CancellationTokenSource stopping = new();
    private volatile int rootIndex;

    /// <inheritdoc/>
    public bool FiltersFiles => inner.FiltersFiles;

    /// <inheritdoc/>
    public bool HidesDirectoriesWithoutFiles => inner.HidesDirectoriesWithoutFiles;

    /// <summary>Gets what was kept so far.</summary>
    public ScanProgress Progress => new(Interlocked.Read(ref itemCount), Interlocked.Read(ref diskUsage), rootIndex + 1);

    /// <summary>Gets a value indicating whether <see cref="Stop"/> was called.</summary>
    public bool IsStopped => stopping.IsCancellationRequested;

    /// <inheritdoc/>
    public CancellationToken Stopped => stopping.Token;

    /// <summary>Keeps nothing from now on.</summary>
    public void Stop() => stopping.Cancel();

    /// <inheritdoc/>
    public bool IncludesDirectory(ScanEntry directory) => Count(directory, !IsStopped && inner.IncludesDirectory(directory));

    /// <inheritdoc/>
    public bool IncludesFile(ScanEntry file) => Count(file, !IsStopped && inner.IncludesFile(file));

    /// <inheritdoc/>
    public bool MayIncludeByName(ScanEntry file) => !IsStopped && inner.MayIncludeByName(file);

    private bool Count(ScanEntry entry, bool isKept)
    {
        if (isKept)
        {
            Interlocked.Increment(ref itemCount);
            Interlocked.Add(ref diskUsage, entry.DiskUsage);
            MoveToRootOf(entry.FullPath);
        }

        return isKept;
    }

    // The roots are scanned one after another, so only the next one can begin.
    private void MoveToRootOf(string path)
    {
        int next = rootIndex + 1;
        if (next < roots.Count && path.StartsWith(roots[next], StringComparison.Ordinal))
        {
            rootIndex = next;
        }
    }
}
