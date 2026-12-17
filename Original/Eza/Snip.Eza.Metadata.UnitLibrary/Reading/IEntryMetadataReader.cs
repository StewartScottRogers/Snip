namespace Snip.Eza.Metadata.Reading;

/// <summary>Reads the <see cref="EntryMetadata"/> eza shows for one file system entry, without following a final symbolic link.</summary>
public interface IEntryMetadataReader
{
    /// <summary>Reads what the platform gives about <paramref name="path"/>.</summary>
    /// <param name="path">The entry's path.</param>
    /// <returns>The entry's metadata; a fact the platform does not give is null.</returns>
    /// <exception cref="IOException">The entry cannot be read.</exception>
    EntryMetadata Read(string path);
}
