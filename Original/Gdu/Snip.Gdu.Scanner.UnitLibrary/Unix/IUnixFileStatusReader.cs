namespace Snip.Gdu.Scanner.Unix;

/// <summary>The seam <see cref="SystemScanFileSystem"/> reads an entry's <c>lstat</c> through on Linux and macOS.</summary>
internal interface IUnixFileStatusReader
{
    /// <summary>Reads an entry's status without following a symbolic link.</summary>
    /// <param name="path">The entry's absolute path.</param>
    /// <returns>Its status, or <see langword="null"/> when the system refuses (the entry vanished, or access is denied).</returns>
    UnixFileStatus? ReadWithoutFollowing(string path);
}
