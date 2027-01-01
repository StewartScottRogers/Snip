namespace Snip.Diff;

/// <summary>
/// The disk as <c>--no-dereference</c> sees it: a symbolic link is itself, never what it leads to, so it is there even when it
/// leads nowhere and is no directory even when it leads to one. Listing and opening are the underlying file system's.
/// </summary>
/// <param name="following">The file system that follows links.</param>
internal sealed class UnfollowedDiffFileSystem(IDiffFileSystem following) : IDiffFileSystem
{
    public string? LinkTarget(string path) => following.LinkTarget(path);

    public bool IsDirectory(string path) => LinkTarget(path) is null && following.IsDirectory(path);

    public bool Exists(string path) => LinkTarget(path) is not null || following.Exists(path);

    public DiffEntry Look(string path) =>
        LinkTarget(path) is null ? following.Look(path) : new DiffEntry(DiffEntryKind.SymbolicLink, default, 0);

    public IEnumerable<string> List(string path) => following.List(path);

    public (Stream Content, DateTime ModifiedUtc) Open(string path) => following.Open(path);
}
