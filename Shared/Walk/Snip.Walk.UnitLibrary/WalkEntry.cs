namespace Snip.Walk;

/// <summary>One file, directory or link a walk found.</summary>
/// <param name="Path">The search root as it was given, with the names below it joined on.</param>
/// <param name="FullPath">The full path, from the working directory.</param>
/// <param name="Name">The entry's name, without a path.</param>
/// <param name="Depth">How far below its search root it is; the root itself is 0.</param>
/// <param name="Attributes">The attributes of the entry, or of its target when the walk followed it.</param>
/// <param name="IsDirectory">Whether it is a directory, or a link to one that the walk followed.</param>
/// <param name="IsLink">Whether the entry itself is a symbolic link or junction, followed or not.</param>
public sealed record WalkEntry(string Path, string FullPath, string Name, int Depth, FileAttributes Attributes, bool IsDirectory, bool IsLink);
