namespace Snip.Gdu.Scanner.Windows;

/// <summary>
/// The disk usage gdu gives a file on Windows, which tells no block count: its apparent size, unless its attributes say that it takes
/// less. Nothing here opens a file, so an online-only one is never downloaded.
/// </summary>
internal static class WindowsDiskUsage
{
    /// <summary>The attribute of a file whose data is fetched when it is opened; .NET has no name for it.</summary>
    public const FileAttributes RecallOnOpen = (FileAttributes)0x0010_0000;

    /// <summary>The attribute of a file whose data is fetched when it is read; .NET has no name for it.</summary>
    public const FileAttributes RecallOnDataAccess = (FileAttributes)0x0040_0000;

    private const FileAttributes OnlineOnly = RecallOnOpen | RecallOnDataAccess;
    private const FileAttributes MayTakeLess = FileAttributes.Compressed | FileAttributes.SparseFile;

    /// <summary>Gives a file's disk usage.</summary>
    /// <param name="attributes">The file's attributes, as its directory lists them.</param>
    /// <param name="apparentSize">Its apparent size.</param>
    /// <param name="fullPath">Its absolute path.</param>
    /// <param name="findSizeOnDisk">Finds the bytes a compressed or sparse file occupies, or <see langword="null"/>; asked for no other file.</param>
    /// <returns>0 for an online-only file, the bytes a compressed or sparse one occupies, and otherwise, or when those cannot be found, the apparent size.</returns>
    public static long Of(FileAttributes attributes, long apparentSize, string fullPath, Func<string, long?> findSizeOnDisk)
    {
        if ((attributes & OnlineOnly) != 0)
        {
            return 0;
        }

        return (attributes & MayTakeLess) != 0 ? findSizeOnDisk(fullPath) ?? apparentSize : apparentSize;
    }
}
