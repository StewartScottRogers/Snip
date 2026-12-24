namespace Snip.Gdu.Scanner;

/// <summary>One file-system entry as the scan's file-system seam reports it, without following a symbolic link.</summary>
/// <param name="Name">The entry's own name.</param>
/// <param name="FullPath">The entry's absolute path.</param>
/// <param name="Kind">What kind of entry it is.</param>
/// <param name="ApparentSize">Its apparent size in bytes (a directory's own entry size, not its contents).</param>
/// <param name="DiskUsage">The bytes it occupies on disk (a directory's own, not its contents).</param>
/// <param name="ModificationTime">Its last modification time.</param>
public sealed record ScanEntry(
    string Name,
    string FullPath,
    ScanEntryKind Kind,
    long ApparentSize,
    long DiskUsage,
    DateTimeOffset ModificationTime)
{
    /// <summary>Gets the device the entry lives on, where the file system exposes it.</summary>
    public ulong? Device { get; init; }

    /// <summary>Gets the entry's inode number, where the file system exposes it.</summary>
    public ulong? Inode { get; init; }

    /// <summary>Gets how many hard links the entry has (1 where the file system does not say).</summary>
    public long LinkCount { get; init; } = 1;

    /// <summary>Gets a value indicating whether it is a named pipe, socket or device (never set on Windows). A listed one is a file to gdu, one given as a root is not (<see cref="ScanRoots.FollowedEntry"/>).</summary>
    public bool IsPipeSocketOrDevice { get; init; }

    /// <summary>Gets why the system would not describe the entry, in Go's words, or <see langword="null"/>; its sizes and time are then not known.</summary>
    public string? StatusRefusal { get; init; }
}
