using Snip.Eza.Metadata;
using Snip.Eza.Metadata.Reading;
using Snip.UnixPaths;

namespace Snip.Eza.Listing;

/// <summary>
/// Adds up everything below a directory for <c>--total-size</c>. Measured on eza 0.23.5 (Linux): every file counts its length
/// and blocks and every symbolic link its own length, whatever the filters leave out, across mounts and once for each hard
/// link; the directories themselves count nothing. A directory below that cannot be read counts nothing, and one that is
/// itself listed and cannot be read shows no total.
/// </summary>
/// <param name="metadata">Reads each entry.</param>
internal sealed class EzaDirectoryTotals(IEntryMetadataReader metadata)
{
    private readonly Dictionary<string, (long Bytes, long Blocks)?> totalsByPath = new(StringComparer.Ordinal);

    /// <summary>Returns a directory's metadata holding its totals.</summary>
    /// <param name="directory">The directory's own metadata.</param>
    /// <param name="path">Its path.</param>
    /// <returns>The metadata with the totals, or unchanged when the directory cannot be read.</returns>
    public EntryMetadata AddTo(EntryMetadata directory, string path) => TotalsOf(PathFiles.FullPath(path)) is { } totals
        ? directory with { HoldsTotals = true, Length = totals.Bytes, AllocatedBytes = totals.Blocks }
        : directory;

    // Remembered, because a tree lists every directory below the one just added up.
    private (long Bytes, long Blocks)? TotalsOf(string directoryPath)
    {
        if (!totalsByPath.TryGetValue(directoryPath, out (long Bytes, long Blocks)? totals))
        {
            totals = AddUp(directoryPath);
            totalsByPath.Add(directoryPath, totals);
        }

        return totals;
    }

    private (long Bytes, long Blocks)? AddUp(string directoryPath)
    {
        string[] paths;
        try
        {
            paths = PathFiles.EntriesOf(directoryPath);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return null;
        }

        long bytes = 0;
        long blocks = 0;
        foreach (string path in paths)
        {
            (long entryBytes, long entryBlocks) = CountedFor(path);
            bytes += entryBytes;
            blocks += entryBlocks;
        }

        return (bytes, blocks);
    }

    private (long Bytes, long Blocks) CountedFor(string path)
    {
        try
        {
            EntryMetadata entry = metadata.Read(path);
            return entry.Kind == EntryKind.Directory ? TotalsOf(path) ?? default : (entry.Length, entry.AllocatedBytes ?? 0);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            // Deleted since its directory was read.
            return default;
        }
    }
}
