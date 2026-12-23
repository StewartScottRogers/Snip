using Snip.Eza.Metadata;
using Snip.Eza.Settings;

namespace Snip.Eza.Listing;

/// <summary>
/// Reads the metadata an entry is sorted and printed by: its own, or under <c>-X</c>/<c>--dereference</c> a symbolic link's
/// target's; under <c>--total-size</c> a directory's totals, which eza has on Linux and macOS only (measured: on Windows the
/// option changes nothing); and, in a view that shows them or their mark, its extended attributes.
/// </summary>
/// <param name="settings">The run's settings.</param>
/// <param name="host">The disk and platform.</param>
internal sealed class EzaEntryReader(EzaSettings settings, EzaHost host)
{
    private const string Root = "root";

    private readonly EzaDirectoryTotals totals = new(host.Metadata);

    /// <summary>Reads one entry.</summary>
    /// <param name="path">The entry's path.</param>
    /// <returns>The metadata to sort and print by.</returns>
    /// <exception cref="IOException">The entry cannot be read.</exception>
    public EntryMetadata Read(string path) => WithShownFacts(host.Metadata.Read(path), path);

    /// <summary>
    /// Reads one entry of a directory that was read. Measured on eza 0.23.5: an entry that itself cannot be read, because its
    /// directory may not be searched or it was deleted since, is listed all the same, as an empty one without dates; on Linux it
    /// has no permissions, no links, no inode and root for its owner.
    /// </summary>
    /// <param name="path">The entry's path.</param>
    /// <param name="recordedKind">The kind its directory records for it.</param>
    /// <returns>The metadata to sort and print by.</returns>
    public EntryMetadata ReadListed(string path, EntryKind recordedKind)
    {
        EntryMetadata metadata;
        try
        {
            metadata = host.Metadata.Read(path);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            metadata = Unreadable(recordedKind);
        }

        return WithShownFacts(metadata, path);
    }

    private EntryMetadata Unreadable(EntryKind kind) => host.Windows ? new EntryMetadata(kind, 0) : new EntryMetadata(kind, 0)
    {
        UnixMode = UnixFileMode.None,
        LinkCount = 0,
        Inode = 0,
        AllocatedBytes = 0,
        UserId = 0,
        UserName = Root,
        GroupId = 0,
        GroupName = Root,
    };

    private EntryMetadata WithShownFacts(EntryMetadata own, string path)
    {
        EntryMetadata metadata = Shown(own, path);
        return settings.ReadsExtendedAttributes
            ? metadata with { ExtendedAttributes = host.ExtendedAttributes.Read(path, settings.Dereference) }
            : metadata;
    }

    private EntryMetadata Shown(EntryMetadata metadata, string path) => metadata.Kind switch
    {
        EntryKind.Symlink when settings.Dereference => metadata.ShownByTarget(host.LinkTargets.Read(path)),
        EntryKind.Directory when settings.TotalSize && !host.Windows => totals.AddTo(metadata, path),
        _ => metadata,
    };
}
