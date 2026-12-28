namespace Snip.Gdu.Scanner;

/// <summary>
/// What a running scan has found so far in the root it is scanning, for gdu's preview: the files of that directory and the
/// directories of it that are scanned to their ends. <see cref="ScanOptions.Findings"/> gives one to a scan, and
/// <see cref="Copy"/> may be called from another thread while that scan runs.
/// </summary>
/// <remarks>
/// A directory scanned to its end is not changed again until the whole walk is over, when archives are read, shared usage
/// is measured and the totals are added up in place. From then on there is nothing to copy, and the scan waits for a copy
/// that is being made before it goes on. One object serves one scan.
/// </remarks>
public sealed class ScanFindings
{
    // Held for the whole of a copy, and by the scan when the walk ends. Taken before completedLock, never after it.
    private readonly Lock copyLock = new();

    // Held for a moment only: the scan's threads add under it.
    private readonly Lock completedLock = new();
    private List<DiskItem> completed = [];
    private volatile DiskDirectory? root;
    private ScanEntry? rootEntry;

    /// <summary>
    /// Copies what was found so far into a tree of its own, with its totals added up as gdu's preview does, so that nothing
    /// done to it reaches the scan.
    /// </summary>
    /// <returns>The copy, or <see langword="null"/> before the scan has a directory to scan and once its walk is over.</returns>
    public DiskDirectory? Copy()
    {
        lock (copyLock)
        {
            DiskDirectory? copy = null;
            DiskItem[] found = [];
            lock (completedLock)
            {
                if (root is not null)
                {
                    copy = new DiskDirectory(root.Name, rootEntry!);
                    found = [.. completed];
                }
            }

            if (copy is not null)
            {
                CopyInto(copy, found);
                DiskUsageTotals.Compute(copy, filteringFiles: false);
            }

            return copy;
        }
    }

    // The next root of several takes the place of the one before, as in gdu.
    internal void Begin(DiskDirectory directory, ScanEntry entry)
    {
        lock (completedLock)
        {
            completed = [];
            rootEntry = entry;
            root = directory;
        }
    }

    // Takes an item the root keeps; what lies deeper is reached through its directory. An item is complete when it gets here.
    internal void Add(DiskDirectory parent, DiskItem item)
    {
        if (!ReferenceEquals(parent, root))
        {
            return;
        }

        lock (completedLock)
        {
            completed.Add(item);
        }
    }

    // The walk is over: the tree is about to change in place.
    internal void End()
    {
        lock (copyLock)
        {
            lock (completedLock)
            {
                root = null;
                completed = [];
            }
        }
    }

    // The directories being copied are kept on the heap, so a deep tree cannot use up the stack.
    private static void CopyInto(DiskDirectory copy, DiskItem[] found)
    {
        Stack<(DiskDirectory Copy, IEnumerable<DiskItem> Items)> open = new();

        // They came in the order they were finished; a tree lists files first, then directories, each in name order.
        open.Push((copy, found.OrderBy(item => item is DiskDirectory).ThenBy(item => item.Name, DirectoryScan.ByBytes)));
        while (open.TryPop(out (DiskDirectory Copy, IEnumerable<DiskItem> Items) next))
        {
            foreach (DiskItem item in next.Items)
            {
                DiskItem copied = item.CopyWithoutChildren();
                next.Copy.Add(copied);
                if (copied is DiskDirectory directory)
                {
                    open.Push((directory, ((DiskDirectory)item).Children));
                }
            }
        }
    }
}
