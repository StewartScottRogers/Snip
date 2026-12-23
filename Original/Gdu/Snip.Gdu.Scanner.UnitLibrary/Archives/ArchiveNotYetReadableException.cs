namespace Snip.Gdu.Scanner.Archives;

/// <summary>A scan that browses archives met one gdu reads and <c>snip disk</c> cannot yet: a tar file compressed with bzip2 or xz.</summary>
/// <param name="archivePath">The archive's absolute path.</param>
public sealed class ArchiveNotYetReadableException(string archivePath)
    : Exception($"cannot browse '{archivePath}': tar archives compressed with bzip2 or xz are not yet ported from gdu")
{
    /// <summary>Gets the archive's absolute path.</summary>
    public string ArchivePath { get; } = archivePath;
}
