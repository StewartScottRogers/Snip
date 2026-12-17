namespace Snip.Walk;

/// <summary>
/// The file-system questions a walk asks, always with full paths. Any number of threads may call it at once. Every
/// member throws <see cref="IOException"/> or <see cref="UnauthorizedAccessException"/> when the system refuses.
/// </summary>
public interface IWalkFileSystem
{
    /// <summary>Describes what is at <paramref name="path"/> without following it when it is a link.</summary>
    /// <param name="path">A full path.</param>
    DirectoryItem Describe(string path);

    /// <summary>Finds what <paramref name="path"/> leads to once every link is followed.</summary>
    /// <param name="path">A full path.</param>
    FollowedFile Follow(string path);

    /// <summary>
    /// Lists the entries of the directory at <paramref name="path"/>, in no particular order. Failures may come from
    /// the call or while the entries are read.
    /// </summary>
    /// <param name="path">A full path.</param>
    IEnumerable<DirectoryItem> List(string path);
}
