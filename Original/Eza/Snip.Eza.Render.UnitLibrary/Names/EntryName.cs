using Snip.Eza.Metadata;
using Snip.Eza.Render.Names.Links;

namespace Snip.Eza.Render.Names;

/// <summary>What eza needs to know about one entry to print its name cell.</summary>
/// <param name="Name">The name as eza lists it, without a directory: the file name inside a directory, or a FILE argument's last part.</param>
/// <param name="Kind">The entry's own kind (a symbolic link is <see cref="EntryKind.Symlink"/>).</param>
/// <param name="AbsolutePath">The absolute path, symbolic links kept, printed by <c>--absolute=on</c>.</param>
/// <param name="ResolvedPath">
/// The absolute path with symbolic links resolved, printed by <c>--absolute=follow</c> and linked by <c>--hyperlink</c>; on
/// Windows it keeps the <c>\\?\</c> prefix eza prints. <see langword="null"/> for an entry eza resolves no path for: the name is
/// then printed instead, without a hyperlink.
/// </param>
public sealed record EntryName(string Name, EntryKind Kind, string AbsolutePath, string? ResolvedPath)
{
    /// <summary>Gets the branches a tree draws before the entry, painted <c>xx</c>; empty elsewhere.</summary>
    public string Branches { get; init; } = string.Empty;

    /// <summary>Gets a FILE argument's parent with its separator, already quoted, printed after the icon and painted <c>lp</c>, its control characters escaped and painted <c>cc</c>; empty for none.</summary>
    public string Parent { get; init; } = string.Empty;

    /// <summary>Gets what a symbolic link leads to, or <see langword="null"/> when the entry is no link or its target is not shown (<c>-X</c>).</summary>
    public LinkTarget? LinkTarget { get; init; }

    /// <summary>Gets the kind whose icon the entry gets: its own, or a symbolic link's target's; defaults to <see cref="Kind"/>.</summary>
    public EntryKind IconKind { get; init; } = Kind;

    /// <summary>Gets the kind whose <c>-F</c> mark the entry gets: its own, or for a link shown with its target, the target's; defaults to <see cref="Kind"/>.</summary>
    public EntryKind ClassifyKind { get; init; } = Kind;

    /// <summary>Gets a value indicating whether a regular file is executable.</summary>
    public bool IsExecutable { get; init; }

    /// <summary>Gets a value indicating whether a directory has no entries.</summary>
    public bool IsEmptyDirectory { get; init; }

    /// <summary>Gets a value indicating whether a directory has a file system mounted on it, which paints its name <c>mp</c>.</summary>
    public bool IsMountPoint { get; init; }

    /// <summary>Gets the name without its directory, which picks the icon: the text after the last separator of <see cref="Name"/>.</summary>
    public string FileName => Path.GetFileName(Name.TrimEnd('/', Path.DirectorySeparatorChar)) is { Length: > 0 } fileName ? fileName : Name;
}
