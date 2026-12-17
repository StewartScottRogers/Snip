namespace Snip.Duff.Grouping;

/// <summary>One regular file handed to duff's grouping, in the order duff met it.</summary>
/// <param name="Path">The path as duff reports it.</param>
/// <param name="Size">The file's size in bytes when it was met.</param>
/// <param name="Identity">The file's device and inode, or <see langword="null"/> where the platform does not know them.</param>
public sealed record DuffFileEntry(string Path, long Size, DuffFileIdentity? Identity);
