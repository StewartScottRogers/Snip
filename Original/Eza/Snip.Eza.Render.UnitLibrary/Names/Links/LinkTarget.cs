using Snip.Eza.Metadata;

namespace Snip.Eza.Render.Names.Links;

/// <summary>What eza needs to know about a symbolic link's target to print it after the link's name.</summary>
/// <param name="Path">The target exactly as the link stores it (<c>readlink</c>), relative or absolute.</param>
/// <param name="Kind">The kind of what the link finally resolves to, through any chain of links; ignored when <paramref name="IsBroken"/>.</param>
/// <param name="IsBroken">Whether the target does not resolve: it does not exist, or the links loop.</param>
public sealed record LinkTarget(string Path, EntryKind Kind, bool IsBroken)
{
    /// <summary>Gets a value indicating whether the resolved target is an executable regular file.</summary>
    public bool IsExecutable { get; init; }

    /// <summary>Gets a value indicating whether the resolved target is a directory with a file system mounted on it, which paints its name <c>mp</c>.</summary>
    public bool IsMountPoint { get; init; }
}
