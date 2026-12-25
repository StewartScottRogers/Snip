using Snip.Eza.Metadata;
using Snip.Eza.Metadata.Reading;
using Snip.Eza.Render.Names;
using Snip.Eza.Render.Names.Links;
using Snip.Eza.Render.Rendering;
using Snip.Eza.Sorting;
using Snip.UnixPaths;

namespace Snip.Eza.Listing;

/// <summary>
/// Turns an entry the filters and sorts saw into the <see cref="ListedEntry"/> the renderer prints: its name, its paths
/// (measured: <c>--absolute=follow</c> prints a Windows path with its <c>\\?\</c> prefix), what picks its icon and mark, and
/// what a symbolic link leads to.
/// </summary>
/// <param name="names">The name settings, which say whether icons are shown (and so whether an empty directory is looked for) and whether paths are resolved.</param>
/// <param name="showsLinkTargets">Whether a link's target is read: always but under <c>-X</c>.</param>
/// <param name="linkTargets">Reads what a link leads to.</param>
/// <param name="identityOf">Resolves every symbolic link in the path of a file or directory that exists.</param>
/// <param name="windows">Whether the paths are Windows paths.</param>
internal sealed class EzaListedEntries(NameSettings names, bool showsLinkTargets, ILinkTargetMetadataReader linkTargets, Func<string, string> identityOf, bool windows)
{
    private const string WindowsExtendedPrefix = @"\\?\";

    /// <summary>Builds the entry.</summary>
    /// <param name="entry">The entry.</param>
    /// <param name="path">The entry's path, as the listing reached it.</param>
    /// <returns>The listed entry.</returns>
    public ListedEntry Create(EzaEntry entry, string path)
    {
        EntryMetadata metadata = entry.Metadata;
        LinkTarget? target = showsLinkTargets && entry.IsSymlink ? TargetOf(path) : null;
        string fullPath = PathFiles.FullPath(path);
        bool isBrokenLink = metadata.IsBrokenLink || target is { IsBroken: true };
        EntryName entryName = new(entry.Name, metadata.Kind, IsText(fullPath) ? fullPath : entry.Name, Resolved(path, isBrokenLink))
        {
            LinkTarget = target,
            IconKind = IconKindOf(entry),
            IsExecutable = IsExecutable(metadata),
            IsEmptyDirectory = IsShownEmpty(entry, path),
        };
        return new ListedEntry(entryName, metadata);
    }

    // Measured: eza prints the name alone, without a hyperlink, for a path that is not UTF-8.
    private bool IsText(string path) => windows || !PathBytes.HasByteOutsideUtf8(path);

    private static EntryKind IconKindOf(EzaEntry entry) =>
        entry.IsSymlink && entry.LinksToDirectory ? EntryKind.Directory : entry.Metadata.Kind;

    // Measured: a link that cannot itself be read, because its directory may not be searched, is listed without an arrow.
    private LinkTarget? TargetOf(string path)
    {
        if (linkTargets.ReadText(path) is not { } text)
        {
            return null;
        }

        string shown = EzaPathText.Shown(text, windows);
        return linkTargets.Read(path) is { } target
            ? new LinkTarget(shown, target.Kind, IsBroken: false) { IsExecutable = IsExecutable(target) }
            : new LinkTarget(shown, EntryKind.File, IsBroken: true);
    }

    private static bool IsExecutable(EntryMetadata metadata) =>
        metadata.Kind == EntryKind.File && metadata.UnixMode is UnixFileMode mode && mode.HasFlag(UnixFileMode.UserExecute);

    // Measured: a directory that cannot be read has the icon of one that holds something.
    private bool IsShownEmpty(EzaEntry entry, string path)
    {
        if (!names.ShowIcons || !entry.IsDirectory)
        {
            return false;
        }

        try
        {
            return PathFiles.IsEmptyDirectory(path);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }

    // Measured: a broken link resolves to itself in its resolved directory, and a FILE that is a broken link's bare name to nothing.
    private string? Resolved(string path, bool isBrokenLink)
    {
        if (!names.Hyperlink && names.Absolute != AbsoluteMode.Follow)
        {
            return null;
        }

        string absolute = PathFiles.FullPath(path);
        if (!isBrokenLink)
        {
            return Printed(identityOf(absolute));
        }

        return Path.GetDirectoryName(path) is { Length: > 0 } ? Printed(Path.Join(identityOf(Path.GetDirectoryName(absolute)!), Path.GetFileName(absolute))) : null;
    }

    private string? Printed(string path) => IsText(path) ? WithPrefix(path) : null;

    private string WithPrefix(string path) => windows && !path.StartsWith(WindowsExtendedPrefix, StringComparison.Ordinal) ? WindowsExtendedPrefix + path : path;
}
