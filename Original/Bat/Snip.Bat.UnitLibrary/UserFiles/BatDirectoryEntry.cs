namespace Snip.Bat.UserFiles;

/// <summary>An entry of a directory.</summary>
/// <param name="Name">Its name.</param>
/// <param name="Length">A file's size in bytes; <see langword="null"/> for a directory or a symbolic link.</param>
/// <param name="IsDirectory">Whether it is a directory, and not a link to one.</param>
internal sealed record BatDirectoryEntry(string Name, long? Length, bool IsDirectory);
