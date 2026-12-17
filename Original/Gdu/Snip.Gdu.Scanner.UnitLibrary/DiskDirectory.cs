namespace Snip.Gdu.Scanner;

/// <summary>A directory in a scanned tree, with its counted children: files first, then directories, each in name order, as gdu lists them.</summary>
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
        OwnModificationTime = entry.ModificationTime;
    }

    /// <summary>Gets its counted children: files first, then directories, each in name order.</summary>
    public IReadOnlyList<DiskItem> Children => _children;

    /// <summary>Gets why it could not be read (Go's error text), or <see langword="null"/> when it was read.</summary>
    public string? ReadError { get; private set; }

    /// <summary>Gets its own entry's apparent size, before its children are added.</summary>
    public long OwnApparentSize { get; }

    /// <summary>Gets its own entry's disk usage, before its children are added.</summary>
    public long OwnDiskUsage { get; }

    /// <summary>Gets its own entry's modification time, before its children are compared.</summary>
    public DateTimeOffset OwnModificationTime { get; }

    internal void Add(DiskItem child) => _children.Add(child);

    internal void MarkUnreadable(string reason)
    {
        ReadError = reason;
        Flag = DiskItemFlag.ReadError;
    }
}
