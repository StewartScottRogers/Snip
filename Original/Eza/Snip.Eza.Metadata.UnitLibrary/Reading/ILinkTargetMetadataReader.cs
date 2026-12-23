namespace Snip.Eza.Metadata.Reading;

/// <summary>Reads the <see cref="EntryMetadata"/> of what a symbolic link finally leads to.</summary>
public interface ILinkTargetMetadataReader
{
    /// <summary>Reads the target of the link at <paramref name="linkPath"/>, through any chain of links.</summary>
    /// <param name="linkPath">The link's path.</param>
    /// <returns>The target's metadata, or <see langword="null"/> when the link is broken: no target, or a loop.</returns>
    EntryMetadata? Read(string linkPath);
}
