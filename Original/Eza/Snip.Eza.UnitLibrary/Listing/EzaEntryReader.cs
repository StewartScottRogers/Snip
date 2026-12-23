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
    private readonly EzaDirectoryTotals totals = new(host.Metadata);

    /// <summary>Reads one entry.</summary>
    /// <param name="path">The entry's path.</param>
    /// <returns>The metadata to sort and print by.</returns>
    /// <exception cref="IOException">The entry cannot be read.</exception>
    public EntryMetadata Read(string path)
    {
        EntryMetadata metadata = Shown(host.Metadata.Read(path), path);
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
