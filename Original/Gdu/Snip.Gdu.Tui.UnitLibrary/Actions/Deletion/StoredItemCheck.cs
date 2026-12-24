using Snip.Gdu.Scanner;

namespace Snip.Gdu.Tui.Actions.Deletion;

/// <summary>
/// Tells whether an item listed from a database (<c>--read-from-storage</c>) is still what was stored, however long ago. gdu
/// deletes whatever has its name by now.
/// </summary>
/// <param name="disk">The disk as a scan reads it.</param>
internal sealed class StoredItemCheck(IScanFileSystem disk)
{
    /// <summary>Why an item is left alone that is no longer what was stored.</summary>
    public const string ChangedRefusal = "it has changed on disk since it was stored, press r to scan again";

    /// <summary>Why nothing is deleted below a scanned directory that is a link by now, or was one when it was stored: the database does not tell which.</summary>
    public const string LinkedRootRefusal = "the scanned directory is a link and may lead elsewhere than when it was stored, press r to scan again";

    /// <summary>Why an item is left alone whose name Windows can take for another file's.</summary>
    public const string AmbiguousNameRefusal = "Windows can take its name for that of another file, press r to scan again";

    /// <summary>Compares an item, and everything below it, with the disk.</summary>
    /// <param name="item">The item.</param>
    /// <returns>
    /// The refusal when anything there is of another kind, size or modification time than stored, was not stored, or cannot be
    /// read; <see langword="null"/> when all is as stored or is gone.
    /// </returns>
    public string? FindChange(DiskItem item)
    {
        if (LinkedRootRefusalOf(item) is string refusal)
        {
            return refusal;
        }

        if (!IsNamedPlainly(item))
        {
            return AmbiguousNameRefusal;
        }

        bool isUnchanged = disk.GetEntry(item.FullPath) is ScanEntry entry ? HoldsWhatWasStored(item, entry) : !IsBelowAFile(item);
        return isUnchanged ? null : ChangedRefusal;
    }

    private bool HoldsWhatWasStored(DiskItem item, ScanEntry entry)
    {
        Stack<(DiskItem Stored, ScanEntry Entry)> pending = new([(item, entry)]);
        while (pending.TryPop(out (DiskItem Stored, ScanEntry Entry) next))
        {
            bool isAsStored = next.Stored switch
            {
                DiskDirectory { IsOfArchive: true } archive => IsTheArchiveStored(archive, next.Entry),
                DiskDirectory directory => TryPushEntries(pending, directory, next.Entry),
                _ => IsAsStored((DiskFile)next.Stored, next.Entry),
            };
            if (!isAsStored)
            {
                return false;
            }
        }

        return true;
    }

    private string? LinkedRootRefusalOf(DiskItem item)
    {
        DiskItem root = item;
        while (root.Parent is DiskDirectory above)
        {
            root = above;
        }

        return disk.GetEntry(root.FullPath) is { Kind: ScanEntryKind.SymbolicLink } ? LinkedRootRefusal : null;
    }

    // Deleting takes a name as it is, and the scan reads "notes." as "notes": what is compared must be what is deleted. A colon leads to
    // a part of a file or, as in "d::$INDEX_ALLOCATION", to a directory of another name. The root may have a short name, as given.
    private bool IsNamedPlainly(DiskItem item)
    {
        if (!disk.IsWindows)
        {
            return true;
        }

        for (DiskItem below = item; below.Parent is DiskDirectory above; below = above)
        {
            if (below.Name.Contains(':', StringComparison.Ordinal) || IsShortNameOfAnother(below, above))
            {
                return false;
            }
        }

        return LeadsToItself(item.FullPath);
    }

    // An item called "REPORT~1" may be gone, and that be the short name of "report of May" by now: its directory lists only the latter.
    private bool IsShortNameOfAnother(DiskItem item, DiskDirectory above) =>
        item.Name.Contains('~', StringComparison.Ordinal)
        && disk.GetEntry(item.FullPath) is not null
        && ListOrNull(above.FullPath)?.Any(entry => entry.Name.Equals(item.Name, StringComparison.OrdinalIgnoreCase)) != true;

    private bool LeadsToItself(string path) => !disk.IsWindows || disk.GetFullPath(path) == path;

    // An entry of an archive the scan read as a directory is not gone: the archive holds it.
    private bool IsBelowAFile(DiskItem item)
    {
        for (DiskItem below = item; below.Parent is DiskDirectory { Parent: not null } above; below = above)
        {
            if (disk.GetEntry(above.FullPath) is ScanEntry entry)
            {
                return entry.Kind != ScanEntryKind.Directory;
            }
        }

        return false;
    }

    // False when the entry is no directory, cannot be listed, or holds something that was not stored.
    private bool TryPushEntries(Stack<(DiskItem Stored, ScanEntry Entry)> pending, DiskDirectory directory, ScanEntry entry)
    {
        if (entry.Kind != ScanEntryKind.Directory || ListOrNull(entry.FullPath) is not IReadOnlyList<ScanEntry> entries)
        {
            return false;
        }

        ILookup<string, DiskItem> stored = directory.Children.ToLookup(child => child.Name, StringComparer.Ordinal);
        if (!entries.All(child => stored.Contains(child.Name) && LeadsToItself(child.FullPath)))
        {
            return false;
        }

        foreach (ScanEntry child in entries)
        {
            pending.Push((stored[child.Name].First(), child));
        }

        return true;
    }

    private IReadOnlyList<ScanEntry>? ListOrNull(string path)
    {
        try
        {
            return disk.ReadDirectory(path);
        }
        catch (DirectoryReadException)
        {
            return null;
        }
    }

    // On the disk it is the archive file, whose size and time it is stored with. What it holds is only in there.
    private static bool IsTheArchiveStored(DiskDirectory stored, ScanEntry entry) =>
        entry.Kind == ScanEntryKind.RegularFile && stored.ApparentSize == entry.ApparentSize
        && stored.ModificationTime.ToUnixTimeSeconds() == entry.ModificationTime.ToUnixTimeSeconds();

    private static bool IsAsStored(DiskFile stored, ScanEntry entry) =>
        entry.Kind != ScanEntryKind.Directory && stored.IsRegular == (entry.Kind == ScanEntryKind.RegularFile) && (WasEmptied(stored, entry) || HasStoredFigures(stored, entry));

    // A file emptied in the UI is stored without a time.
    private static bool WasEmptied(DiskFile stored, ScanEntry entry) =>
        stored.ModificationTime == DateTimeOffset.MinValue && stored.ApparentSize == 0 && entry.ApparentSize == 0;

    // The database keeps whole seconds, and no size for a hard link that is counted elsewhere.
    private static bool HasStoredFigures(DiskFile stored, ScanEntry entry) =>
        stored.ModificationTime.ToUnixTimeSeconds() == entry.ModificationTime.ToUnixTimeSeconds()
        && IsSameLink(stored, entry)
        && (stored.ApparentSize == entry.ApparentSize || (stored.ApparentSize == 0 && stored.Inode is not null));

    // Kept for hard links only, and not told by Windows.
    private static bool IsSameLink(DiskFile stored, ScanEntry entry) => stored.Inode is null || entry.Inode is null || stored.Inode == entry.Inode;
}
