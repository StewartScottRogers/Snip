namespace Snip.Gdu.Tui.Actions.Deletion;

/// <summary>What is on the disk at a path, now rather than when it was scanned.</summary>
internal enum DiskEntryKind
{
    /// <summary>Nothing.</summary>
    Missing,

    /// <summary>A file, or an entry that cannot be looked at: changing it then says why.</summary>
    File,

    /// <summary>A directory whose entries are its own.</summary>
    Directory,

    /// <summary>A symbolic link, a junction or a volume's mount point, which is deleted itself and never followed.</summary>
    Link,
}
