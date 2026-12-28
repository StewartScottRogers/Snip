namespace Snip.Jq.Builtins.Dates;

/// <summary>Where jq's Linux and macOS builds find their local time zone: the zone files, and the folder they are in.</summary>
/// <param name="readFile">Gives the bytes of a zone file, or <see langword="null"/> when there is none to read at the path.</param>
/// <param name="folderVariable">The value of <c>TZDIR</c>, or <see langword="null"/> when it is not set.</param>
public sealed class JqZoneSource(Func<string, byte[]?> readFile, string? folderVariable = null)
{
    /// <summary>The longest file read; the tz database's are some kilobytes.</summary>
    public const int LongestFile = 1024 * 1024;

    /// <summary>Gets what reads a zone file.</summary>
    public Func<string, byte[]?> ReadFile { get; } = readFile ?? throw new ArgumentNullException(nameof(readFile));

    /// <summary>Gets the value of <c>TZDIR</c>, or <see langword="null"/>.</summary>
    public string? FolderVariable { get; } = folderVariable;

    /// <summary>The zone files of this computer's disk.</summary>
    /// <param name="folderVariable">The value of <c>TZDIR</c>, or <see langword="null"/>.</param>
    /// <returns>The source.</returns>
    public static JqZoneSource OfThisDisk(string? folderVariable) => new(ReadDiskFile, folderVariable);

    /// <summary>
    /// Reads a file of 1 byte to <see cref="LongestFile"/>, following links. The path is untrusted: only a file with a
    /// length is opened, so never a folder, a pipe or a device.
    /// </summary>
    /// <param name="path">The path.</param>
    /// <returns>The bytes, or <see langword="null"/> when there is no such file or it cannot be read.</returns>
    public static byte[]? ReadDiskFile(string path) => ReadDiskFile(path, named => named.ResolveLinkTarget(returnFinalTarget: true));

    /// <summary>As <see cref="ReadDiskFile(string)"/>, asking <paramref name="resolveLink"/> what a link leads to.</summary>
    internal static byte[]? ReadDiskFile(string path, Func<FileInfo, FileSystemInfo?> resolveLink)
    {
        try
        {
            FileInfo named = new(path);
            FileSystemInfo target = (named.Exists ? resolveLink(named) : null) ?? named;
            return ContentsOf(target);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        {
            return null;
        }
    }

    private static byte[]? ContentsOf(FileSystemInfo target)
    {
        if (target is not FileInfo { Exists: true, Length: > 0 and <= LongestFile } file)
        {
            return null;
        }

        using FileStream stream = file.OpenRead();
        byte[] bytes = new byte[file.Length];
        stream.ReadExactly(bytes);
        return bytes;
    }
}
