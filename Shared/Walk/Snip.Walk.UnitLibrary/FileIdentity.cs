namespace Snip.Walk;

/// <summary>What tells one file or directory from every other, whatever path leads to it.</summary>
/// <param name="FileSystem">The file system's number: Unix's <c>st_dev</c>, or the Windows volume serial number.</param>
/// <param name="Number">The file's number in that file system: the inode, or the Windows file index.</param>
public readonly record struct FileIdentity(ulong FileSystem, ulong Number);
