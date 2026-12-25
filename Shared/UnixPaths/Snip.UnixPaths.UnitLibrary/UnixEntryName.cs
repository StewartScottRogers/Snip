namespace Snip.UnixPaths;

/// <summary>One name a directory holds on Linux or macOS.</summary>
/// <param name="Name">The name, as <see cref="PathBytes"/> reads it.</param>
/// <param name="Type">The entry's type as the directory records it: <c>st_mode</c>'s type, 12 bits down, or 0 when the directory does not tell.</param>
public readonly record struct UnixEntryName(string Name, int Type)
{
    private const int DirectoryType = 4;
    private const int LinkType = 10;

    /// <summary>Gets a value indicating whether the directory records a directory.</summary>
    public bool IsDirectory => Type == DirectoryType;

    /// <summary>Gets a value indicating whether the directory records a symbolic link.</summary>
    public bool IsLink => Type == LinkType;
}
