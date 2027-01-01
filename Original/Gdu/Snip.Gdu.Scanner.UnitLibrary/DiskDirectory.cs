namespace Snip.Gdu.Scanner;

/// <summary>
/// A directory in a scanned tree, with its counted children: files first, then directories, each in name order, as gdu
/// lists them. A child can be removed, emptied or replaced by a new scan; the totals of every directory above follow.
/// </summary>
public sealed class DiskDirectory : DiskItem
{
    /// <summary>The apparent size gdu gives a directory left with nothing counted in it, when its own entry size is 0.</summary>
    public const long EmptyDirectoryApparentSize = 512;

    private readonly List<DiskItem> _children = [];

    /// <summary>Initializes a new instance of the <see cref="DiskDirectory"/> class.</summary>
    /// <param name="name">Its name: the absolute path for a root, the entry name below one.</param>
    /// <param name="entry">The entry it was scanned from.</param>
    public DiskDirectory(string name, ScanEntry entry)
        : base(name, entry)
    {
        OwnApparentSize = entry.ApparentSize;
        OwnDiskUsage = entry.DiskUsage;
        Device = entry.Device ?? 0;
    }

    private DiskDirectory(DiskDirectory source)
        : base(source)
    {
        OwnApparentSize = source.OwnApparentSize;
        OwnDiskUsage = source.OwnDiskUsage;
        Device = source.Device;
        ReadError = source.ReadError;
        KeepsTotals = source.KeepsTotals;
    }

    /// <summary>Gets its counted children: files first, then directories, each in name order.</summary>
    public IReadOnlyList<DiskItem> Children => _children;

    /// <summary>Gets why it could not be read (Go's error text), or <see langword="null"/> when it was read.</summary>
    public string? ReadError { get; private set; }

    /// <summary>Gets its own entry's apparent size, before its children are added.</summary>
    public long OwnApparentSize { get; }

    /// <summary>Gets its own entry's disk usage, before its children are added.</summary>
    public long OwnDiskUsage { get; }

    /// <summary>Gets the device it lies on (gdu's <c>dev</c>); 0 when that is not known, as on Windows, in a browsed archive, or where the system would not describe it.</summary>
    public ulong Device { get; }

    /// <summary>Gets a value indicating whether its totals are fixed and never added up again: they came with an export that left out its entries (gdu's <c>statsFromJSON</c>), or it stands for a browsed archive.</summary>
    internal bool KeepsTotals { get; set; }

    /// <summary>
    /// Gets a value indicating whether it stands for a browsed archive or for a directory in one (gdu's <c>IsArchiveDir</c>): what it holds is
    /// not on the disk, whatever its path leads to there.
    /// </summary>
    public bool IsOfArchive => Flag is DiskItemFlag.Zip or DiskItemFlag.Tar;

    /// <summary>Gets the top of the tree it is in.</summary>
    internal DiskDirectory TreeTop
    {
        get
        {
            DiskDirectory top = this;
            while (top.Parent is not null)
            {
                top = top.Parent;
            }

            return top;
        }
    }

    /// <summary>
    /// Removes a child and takes it out of the totals of this directory and every one above, as gdu does after a
    /// delete. As in gdu, modification times and flags stay as they were, and a directory left with nothing in it has
    /// no size, not <see cref="EmptyDirectoryApparentSize"/>.
    /// </summary>
    /// <param name="child">The child to remove.</param>
    /// <exception cref="ArgumentException"><paramref name="child"/> is not a child of this directory.</exception>
    public void Remove(DiskItem child)
    {
        int index = IndexOf(child);
        ItemRemovalTotals.Subtract(this, child);
        _children.RemoveAt(index);
        child.Parent = null;
    }

    /// <summary>
    /// Puts a file of 0 bytes in a file's place, as gdu does once it has truncated the file on disk: it keeps the name
    /// and flag, and loses its modification time and its hard links.
    /// </summary>
    /// <param name="file">The file that was emptied.</param>
    /// <returns>The file now in its place.</returns>
    /// <exception cref="ArgumentException"><paramref name="file"/> is not a child of this directory.</exception>
    public DiskFile ReplaceWithEmptyFile(DiskFile file)
    {
        int index = IndexOf(file);
        ScanEntryKind kind = file.IsRegular ? ScanEntryKind.RegularFile : ScanEntryKind.Other;
        DiskFile empty = new(file.Name, new ScanEntry(file.Name, file.FullPath, kind, 0, 0, DateTimeOffset.MinValue)) { Flag = file.Flag };
        ReplaceAt(index, empty);
        return empty;
    }

    /// <summary>
    /// Puts a new scan of a child in its place, under the child's name, and adds up the whole tree's totals again, as
    /// gdu does after a rescan. As in gdu, a directory above keeps a modification time later than anything now in it,
    /// and keeps <see cref="DiskItemFlag.ErrorBelow"/>.
    /// </summary>
    /// <param name="child">The child that was scanned again.</param>
    /// <param name="scanned">The root of the new scan.</param>
    /// <param name="filteringFiles">Whether the scan filtered files (<see cref="IScanFilter.FiltersFiles"/>).</param>
    /// <exception cref="ArgumentException"><paramref name="child"/> is not a child of this directory.</exception>
    public void ReplaceWithNewScan(DiskItem child, DiskItem scanned, bool filteringFiles)
    {
        ArgumentNullException.ThrowIfNull(scanned);
        int index = IndexOf(child);
        scanned.Name = child.Name;
        if (IsOfArchive && scanned is DiskDirectory { Children.Count: 0 } empty)
        {
            // gdu adds up nothing below an archive again, so what it cannot read there keeps no size but its own.
            empty.ApparentSize = empty.OwnApparentSize;
        }

        ReplaceAt(index, scanned);
        DiskUsageTotals.Compute(TreeTop, filteringFiles);
    }

    internal override DiskItem CopyWithoutChildren() => new DiskDirectory(this);

    internal void Add(DiskItem child)
    {
        _children.Add(child);
        child.Parent = this;
    }

    /// <summary>Puts an item in the place of a child before the totals are computed, so it changes none; calls for different places may run at once.</summary>
    internal void PutInPlace(int index, DiskItem item)
    {
        _children[index].Parent = null;
        _children[index] = item;
        item.Parent = this;
    }

    internal void MarkUnreadable(string reason)
    {
        ReadError = reason;
        Flag = DiskItemFlag.ReadError;
    }

    private int IndexOf(DiskItem child)
    {
        ArgumentNullException.ThrowIfNull(child);
        int index = _children.IndexOf(child);
        return index >= 0 ? index : throw new ArgumentException($"'{child.Name}' is not a child of '{Name}'.", nameof(child));
    }

    // Keeps the place: the first link in child order is the one counted.
    private void ReplaceAt(int index, DiskItem replacement)
    {
        DiskItem replaced = _children[index];
        ItemRemovalTotals.Subtract(this, replaced);
        replaced.Parent = null;
        _children[index] = replacement;
        replacement.Parent = this;
        ItemRemovalTotals.AddToChain(this, replacement.ItemCount, replacement.ApparentSize, replacement.DiskUsage);
    }
}
