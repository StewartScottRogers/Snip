using Snip.Eza.Metadata;
using Snip.Eza.Render.Names;
using Snip.Eza.Render.Rendering;
using Snip.Eza.Sorting;

namespace Snip.Eza.Listing;

/// <summary>
/// Turns an entry the filters and sorts saw into the <see cref="ListedEntry"/> the renderer prints: its name, its paths
/// (measured: <c>--absolute=follow</c> prints a Windows path with its <c>\\?\</c> prefix) and what picks its icon and mark.
/// </summary>
/// <param name="names">The name settings, which say whether icons are shown (and so whether an empty directory is looked for).</param>
/// <param name="windows">Whether the paths are Windows paths.</param>
internal sealed class EzaListedEntries(NameSettings names, bool windows)
{
    private const string WindowsExtendedPrefix = @"\\?\";

    /// <summary>Builds the entry.</summary>
    /// <param name="entry">The entry.</param>
    /// <param name="path">The entry's path, as the listing reached it.</param>
    /// <param name="name">The name to print for it.</param>
    /// <returns>The listed entry.</returns>
    public ListedEntry Create(EzaEntry entry, string path, string name)
    {
        EntryMetadata metadata = entry.Metadata;
        string absolute = Path.GetFullPath(path);
        EntryName entryName = new(name, metadata.Kind, absolute, Resolved(absolute, metadata.IsBrokenLink))
        {
            IconKind = entry.IsSymlink && entry.LinksToDirectory ? EntryKind.Directory : metadata.Kind,
            IsExecutable = IsExecutable(metadata),
            IsEmptyDirectory = names.ShowIcons && IsEmptyDirectory(entry, path),
        };
        return new ListedEntry(entryName, metadata);
    }

    private static bool IsExecutable(EntryMetadata metadata) =>
        metadata.Kind == EntryKind.File && metadata.UnixMode is UnixFileMode mode && mode.HasFlag(UnixFileMode.UserExecute);

    // Measured: a directory that cannot be read has the icon of one that holds something.
    private static bool IsEmptyDirectory(EzaEntry entry, string path)
    {
        if (!entry.IsDirectory)
        {
            return false;
        }

        try
        {
            return !Directory.EnumerateFileSystemEntries(path).Any();
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }

    private string Resolved(string absolute, bool isBrokenLink)
    {
        string resolved = isBrokenLink ? absolute : EzaLinkResolution.Resolve(absolute);
        return windows ? WindowsExtendedPrefix + resolved : resolved;
    }
}
