namespace Snip.Eza.Metadata.Reading;

/// <summary>
/// Reads <see cref="EntryMetadata"/> on Windows from <see cref="FileSystemInfo"/>: kind, length, attributes and times.
/// eza 0.23.5 on Windows shows the modified time for <c>--changed</c>, so <see cref="EntryMetadata.Changed"/> is the
/// last write time; it shows no link count, inode, blocks or owners, so those stay null.
/// </summary>
internal static class WindowsEntryMetadataReader
{
    private const int PathNotFound = 3;
    private const int InvalidName = 123;
    private const int NotADirectory = 267;

    // From here on Windows reads a path only in its \\?\ form, which .NET asks with and WindowsPathRefusal does not.
    private const int LongPathLength = 248;

    /// <summary>Reads <paramref name="path"/> without following a final link.</summary>
    /// <param name="path">The entry's path.</param>
    /// <returns>The entry's metadata.</returns>
    /// <exception cref="IOException">
    /// The entry does not exist or cannot be read, or Windows can hold no such name; <see cref="Exception.HResult"/> holds Windows' error number.
    /// </exception>
    public static EntryMetadata Read(string path)
    {
        EntryMetadata metadata;
        try
        {
            metadata = ReadExisting(path);
        }
        catch (ArgumentException exception)
        {
            // .NET asks Windows nothing about a path that is empty or holds only spaces. The numbers are measured.
            throw new IOException(exception.Message, path.Length == 0 ? PathNotFound : InvalidName);
        }
        catch (Exception exception) when (Path.GetFullPath(path).Length < LongPathLength && exception is IOException or UnauthorizedAccessException)
        {
            throw new IOException(exception.Message, WindowsPathRefusal.ErrorOf(path, exception.HResult));
        }

        // .NET drops the separator after a file's name.
        return metadata.Kind == EntryKind.File && Path.EndsInDirectorySeparator(path)
            ? throw new IOException($"Not a directory: '{path}'", NotADirectory)
            : metadata;
    }

    private static EntryMetadata ReadExisting(string path)
    {
        FileAttributes attributes = File.GetAttributes(path);
        bool isDirectory = attributes.HasFlag(FileAttributes.Directory);
        FileSystemInfo info = isDirectory ? new DirectoryInfo(path) : new FileInfo(path);
        EntryKind kind = attributes.HasFlag(FileAttributes.ReparsePoint) && WindowsLink.ReadText(path) is not null ? EntryKind.Symlink : isDirectory ? EntryKind.Directory : EntryKind.File;
        long length = info is FileInfo file ? file.Length : 0;
        DateTimeOffset modified = info.LastWriteTimeUtc;
        return new EntryMetadata(kind, length)
        {
            Modified = modified,
            Accessed = info.LastAccessTimeUtc,
            Changed = modified,
            Created = info.CreationTimeUtc,
            WindowsAttributes = attributes,
        };
    }
}
