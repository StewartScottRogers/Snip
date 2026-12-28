namespace Snip.Gdu.Scanner;

/// <summary>One item of a scanned tree, a file or a directory, with the totals gdu reports for it.</summary>
public abstract class DiskItem
{
    private readonly string _entryPath;
    /// <summary>Initializes a new instance of the <see cref="DiskItem"/> class from its entry's own figures.</summary>
    /// <param name="name">Its name: the absolute path for a root, the entry name below one.</param>
    /// <param name="entry">The entry it was scanned from.</param>
    protected DiskItem(string name, ScanEntry entry)
    {
        ArgumentNullException.ThrowIfNull(entry);
        Name = name;
        _entryPath = entry.FullPath;
        ApparentSize = entry.ApparentSize;
        DiskUsage = entry.DiskUsage;
        ModificationTime = entry.ModificationTime;
        ItemCount = 1;
    }

    /// <summary>Initializes a new instance of the <see cref="DiskItem"/> class as a copy of another, in no tree.</summary>
    /// <param name="source">The item copied.</param>
    private protected DiskItem(DiskItem source)
    {
        Name = source.Name;
        _entryPath = source._entryPath;
        ParentPathSeparator = source.ParentPathSeparator;
        ApparentSize = source.ApparentSize;
        DiskUsage = source.DiskUsage;
        ModificationTime = source.ModificationTime;
        ItemCount = source.ItemCount;
        Flag = source.Flag;
    }

    /// <summary>Gets its name: the absolute path for a root, the entry name below one (gdu's <c>name</c>).</summary>
    public string Name { get; internal set; }

    /// <summary>Gets the directory that holds it, or <see langword="null"/> at the top of its tree.</summary>
    public DiskDirectory? Parent { get; internal set; }

    /// <summary>Gets its absolute path (empty for the virtual top level over several roots).</summary>
    public string FullPath => ParentPathSeparator is char separator ? PathBelowParents(separator) : _entryPath;

    /// <summary>
    /// Gets the separator that joins the path of <see cref="Parent"/> and its name into its path each time that is asked for, or
    /// <see langword="null"/> when its path is its entry's. A tree read from a file joins them: one path kept for each item
    /// of a deep tree would need memory in the square of the file's size.
    /// </summary>
    internal char? ParentPathSeparator { get; init; }

    /// <summary>Gets its apparent size in bytes, a directory's including everything counted below it (gdu's <c>asize</c>).</summary>
    public long ApparentSize { get; internal set; }

    /// <summary>Gets its disk usage in bytes, a directory's including everything counted below it (gdu's <c>dsize</c>).</summary>
    public long DiskUsage { get; internal set; }

    /// <summary>Gets how many items it is: 1 for a file, itself and every descendant for a directory (gdu's <c>items</c>).</summary>
    public long ItemCount { get; internal set; }

    /// <summary>Gets its modification time, a directory's the latest of its own and its descendants' (gdu's <c>mtime</c>).</summary>
    public DateTimeOffset ModificationTime { get; internal set; }

    /// <summary>Gets its flag, one of <see cref="DiskItemFlag"/>.</summary>
    public char Flag { get; internal set; } = DiskItemFlag.None;

    /// <summary>
    /// Gets a value indicating whether it lies in a browsed archive, at any depth, and so is not on the disk. The directory that stands
    /// for the archive does not: at its path is the archive file.
    /// </summary>
    public bool LiesInArchive
    {
        get
        {
            DiskDirectory? above = Parent;
            while (above is { IsOfArchive: false })
            {
                above = above.Parent;
            }

            return above is not null;
        }
    }

    // A directory's children are for whoever copies it to add.
    internal abstract DiskItem CopyWithoutChildren();

    private string PathBelowParents(char separator)
    {
        Stack<string> names = new();
        DiskItem top = this;
        while (top is { ParentPathSeparator: not null, Parent: DiskDirectory parent })
        {
            names.Push(top.Name);
            top = parent;
        }

        return TreePath.Join(top._entryPath, names, separator);
    }
}
