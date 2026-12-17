namespace Snip.Walk;

/// <summary>One entry of a directory, or a search root, as the file system lists it: links are not followed.</summary>
/// <param name="Name">The entry's name, without a path.</param>
/// <param name="Attributes">The entry's own attributes. A link's may include <see cref="FileAttributes.Directory"/>.</param>
/// <param name="IsLink">Whether the entry is a symbolic link, or on Windows a junction.</param>
public readonly record struct DirectoryItem(string Name, FileAttributes Attributes, bool IsLink);
