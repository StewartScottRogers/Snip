namespace Snip.Gdu.Scanner;

/// <summary>
/// What a running scan has found so far, as gdu counts it for its progress: the directories read and the files kept, each file's disk
/// usage but not a directory's own, all from nothing again at each root. One thread may read it while others scan.
/// </summary>
public sealed class ScanTally
{
    private long itemCount;
    private long diskUsage;
    private volatile bool addsUpTotals;

    /// <summary>Gets how many directories and files were found below the root being scanned, itself included.</summary>
    public long ItemCount => Interlocked.Read(ref itemCount);

    /// <summary>Gets the disk usage of those files in bytes.</summary>
    public long DiskUsage => Interlocked.Read(ref diskUsage);

    /// <summary>Gets a value indicating whether everything is found and only the totals are being added up.</summary>
    public bool AddsUpTotals => addsUpTotals;

    /// <summary>Counts from nothing for the next root.</summary>
    internal void StartRoot()
    {
        Interlocked.Exchange(ref itemCount, 0);
        Interlocked.Exchange(ref diskUsage, 0);
    }

    /// <summary>Counts a directory that was read.</summary>
    internal void AddDirectory() => Interlocked.Increment(ref itemCount);

    /// <summary>Counts a file that was kept.</summary>
    /// <param name="usage">Its disk usage in bytes.</param>
    internal void AddFile(long usage)
    {
        Interlocked.Increment(ref itemCount);
        Interlocked.Add(ref diskUsage, usage);
    }

    /// <summary>Tells that everything is found.</summary>
    internal void StartTotals() => addsUpTotals = true;
}
