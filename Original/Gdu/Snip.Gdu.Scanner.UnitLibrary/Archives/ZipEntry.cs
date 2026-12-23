namespace Snip.Gdu.Scanner.Archives;

/// <summary>What a zip file's central directory tells about one entry.</summary>
/// <param name="Path">Its path in the archive.</param>
/// <param name="IsDirectory">Whether it is a directory.</param>
/// <param name="Size">Its size when extracted.</param>
/// <param name="CompressedSize">What it takes in the archive.</param>
/// <param name="ModificationTime">Its modification time.</param>
internal sealed record ZipEntry(string Path, bool IsDirectory, long Size, long CompressedSize, DateTimeOffset ModificationTime);
