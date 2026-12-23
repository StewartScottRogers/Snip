namespace Snip.Gdu.Storage;

/// <summary>A row of the <c>items</c> table of gdu's database: a scanned file or directory with its totals.</summary>
/// <param name="Id">The row's id, from 1.</param>
/// <param name="ParentId">The id of the directory that holds it, or <see langword="null"/> for the scanned root.</param>
/// <param name="Name">Its base name.</param>
/// <param name="IsDirectory">Whether it is a directory.</param>
/// <param name="ApparentSize">Its apparent size (gdu's <c>size</c>), 0 for a hard link counted elsewhere.</param>
/// <param name="DiskUsage">Its disk usage (gdu's <c>usage</c>), 0 for a hard link counted elsewhere.</param>
/// <param name="ModificationTime">Its modification time in seconds since the Unix epoch.</param>
/// <param name="ItemCount">How many items it is.</param>
/// <param name="Inode">The inode of a file with several hard links (gdu's <c>mli</c>), else 0.</param>
/// <param name="Flag">Its flag.</param>
internal sealed record StoredItem(
    long Id,
    long? ParentId,
    string Name,
    bool IsDirectory,
    long ApparentSize,
    long DiskUsage,
    long ModificationTime,
    long ItemCount,
    ulong Inode,
    char Flag);
