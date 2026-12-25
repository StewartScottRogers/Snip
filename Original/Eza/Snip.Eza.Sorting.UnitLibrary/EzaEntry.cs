using Snip.Eza.Metadata;

namespace Snip.Eza.Sorting;

/// <summary>One entry of a listing as the filters and sort orders see it: its name and the metadata eza read for it.</summary>
/// <param name="Name">The entry's file name as it is shown, without its directory; on Linux and macOS with U+FFFD for what is not UTF-8.</param>
/// <param name="Metadata">The entry's own metadata (a symbolic link's, not its target's).</param>
public sealed record EzaEntry(string Name, EntryMetadata Metadata)
{
    /// <summary>Gets the name that leads to the entry in its directory, whose bytes that are not UTF-8 it keeps as <c>PathBytes</c> does; <see cref="Name"/> unless it has any.</summary>
    public string NameInDirectory { get; init; } = Name;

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
