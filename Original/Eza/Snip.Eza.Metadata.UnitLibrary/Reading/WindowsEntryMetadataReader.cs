namespace Snip.Eza.Metadata.Reading;

/// <summary>
/// Reads <see cref="EntryMetadata"/> on Windows from <see cref="FileSystemInfo"/>: kind, length, attributes and times.
/// eza 0.23.5 on Windows shows the modified time for <c>--changed</c>, so <see cref="EntryMetadata.Changed"/> is the
/// last write time; it shows no link count, inode, blocks or owners, so those stay null.
/// </summary>
internal static class WindowsEntryMetadataReader
{
    /// <summary>Reads <paramref name="path"/> without following a final link.</summary>
    /// <param name="path">The entry's path.</param>
    /// <returns>The entry's metadata.</returns>
    /// <exception cref="IOException">The entry does not exist or cannot be read.</exception>
    public static EntryMetadata Read(string path)
    {
        FileAttributes attributes = File.GetAttributes(path);
        bool isDirectory = attributes.HasFlag(FileAttributes.Directory);
        FileSystemInfo info = isDirectory ? new DirectoryInfo(path) : new FileInfo(path);
        EntryKind kind = info.LinkTarget is not null ? EntryKind.Symlink : isDirectory ? EntryKind.Directory : EntryKind.File;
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
