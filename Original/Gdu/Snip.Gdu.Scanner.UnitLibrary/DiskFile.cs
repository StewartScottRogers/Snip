namespace Snip.Gdu.Scanner;

/// <summary>A file in a scanned tree: anything that is not a directory, a symbolic link included.</summary>
public sealed class DiskFile : DiskItem
{
    /// <summary>Initializes a new instance of the <see cref="DiskFile"/> class.</summary>
    /// <param name="name">Its name: the absolute path for a root, the entry name below one.</param>
    /// <param name="entry">The entry it was scanned from (a followed link's target, renamed).</param>
    public DiskFile(string name, ScanEntry entry)
        : base(name, entry)
    {
        IsRegular = entry.Kind == ScanEntryKind.RegularFile;
        Device = entry.Device;
        Inode = entry.Inode;
        IsHardLinked = entry.Inode is not null && entry.LinkCount > 1;
        Flag = IsHardLinked ? DiskItemFlag.HardLink : IsRegular ? DiskItemFlag.None : DiskItemFlag.NotRegular;
    }

    private DiskFile(DiskFile source)
        : base(source)
    {
        IsRegular = source.IsRegular;
        Device = source.Device;
        Inode = source.Inode;
        IsHardLinked = source.IsHardLinked;
        SymlinkTarget = source.SymlinkTarget;
        SharedUsage = source.SharedUsage;
    }

    /// <summary>Gets a value indicating whether it is a regular file (gdu's <c>notreg</c> is its opposite).</summary>
    public bool IsRegular { get; }

    /// <summary>Gets the device it lives on, where the file system exposes it (gdu's <c>dev</c>).</summary>
    public ulong? Device { get; }

    /// <summary>Gets its inode number, where the file system exposes it (gdu's <c>ino</c>).</summary>
    public ulong? Inode { get; }

    /// <summary>Gets a value indicating whether it has several hard links, so its size counts once in the tree.</summary>
    public bool IsHardLinked { get; }

    /// <summary>Gets the text a symbolic link below a scanned root holds (gdu's <c>GetSymlinkTarget</c>), or empty for anything else.</summary>
    public string SymlinkTarget { get; init; } = string.Empty;

    /// <summary>Gets the disk usage it shares with other files (gdu's <c>shsize</c>), which <see cref="DiskItem.DiskUsage"/> then leaves out; 0 unless measured (<see cref="ScanOptions.SharedUsageMeter"/>) or read from an export.</summary>
    public long SharedUsage { get; internal set; }

    internal override DiskItem CopyWithoutChildren() => new DiskFile(this);
}
