namespace Snip.Eza.Metadata.Reading;

/// <summary>Reads what a symbolic link leads to: its text, and the <see cref="EntryMetadata"/> of what it finally leads to.</summary>
public interface ILinkTargetMetadataReader
{
    /// <summary>Reads the target of the link at <paramref name="linkPath"/>, through any chain of links.</summary>
    /// <param name="linkPath">The link's path.</param>
    /// <returns>The target's metadata, or <see langword="null"/> when the link is broken: no target, or a loop.</returns>
    EntryMetadata? Read(string linkPath);

    /// <summary>Reads the target as the link at <paramref name="linkPath"/> stores it, relative or absolute.</summary>
    /// <param name="linkPath">The link's path.</param>
    /// <returns>The text, or <see langword="null"/> when there is no link there or it cannot be read.</returns>
    string? ReadText(string linkPath);
}
