using Snip.Eza.Metadata;

namespace Snip.Eza.Sorting;

/// <summary>One entry of a listing as the filters and sort orders see it: its name and the metadata eza read for it.</summary>
/// <param name="Name">The entry's file name, without its directory.</param>
/// <param name="Metadata">The entry's own metadata (a symbolic link's, not its target's).</param>
public sealed record EzaEntry(string Name, EntryMetadata Metadata)
{
    /// <summary>Gets a value indicating whether the entry is a symbolic link whose target is a directory.</summary>
    public bool LinksToDirectory { get; init; }

    /// <summary>Gets a value indicating whether the entry is a directory itself.</summary>
    public bool IsDirectory => Metadata.Kind == EntryKind.Directory;

    /// <summary>Gets a value indicating whether the entry is a symbolic link.</summary>
    public bool IsSymlink => Metadata.Kind == EntryKind.Symlink;

    /// <summary>
    /// Gets a value indicating whether eza groups the entry with directories (<c>--group-directories-first</c>
    /// and <c>-last</c>): a directory, or a symbolic link to one.
    /// </summary>
    public bool GroupsAsDirectory => IsDirectory || (IsSymlink && LinksToDirectory);
}
