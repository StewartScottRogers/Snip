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

    /// <summary>Compares an item, and everything below it, with the disk.</summary>
    /// <param name="item">The item.</param>
    /// <returns>
    /// The refusal when anything there is of another kind, size or modification time than stored, was not stored, or cannot be
    /// read; <see langword="null"/> when all is as stored or is gone.
    /// </returns>
    public string? FindChange(DiskItem item)
    {
        if (disk.GetEntry(item.FullPath) is not ScanEntry entry)
        {
            return IsBelowAFile(item) ? ChangedRefusal : null;
        }

        Stack<(DiskItem Stored, ScanEntry Entry)> pending = new([(item, entry)]);
        while (pending.TryPop(out (DiskItem Stored, ScanEntry Entry) next))
        {
            if (!(next.Stored is DiskDirectory directory ? TryPushEntries(pending, directory, next.Entry) : IsAsStored((DiskFile)next.Stored, next.Entry)))
            {
                return ChangedRefusal;
            }
        }

        return null;
    }

    // An entry of an archive the scan read as a directory is not gone: the archive holds it.
    private bool IsBelowAFile(DiskItem item)
    {
        for (DiskDirectory? above = item.Parent; above?.Parent is not null; above = above.Parent)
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
        foreach (ScanEntry child in entries)
        {
            if (stored[child.Name].FirstOrDefault() is not DiskItem storedChild)
            {
                return false;
            }

            pending.Push((storedChild, child));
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

    private static bool IsAsStored(DiskFile stored, ScanEntry entry) =>
        entry.Kind != ScanEntryKind.Directory && stored.IsRegular == (entry.Kind == ScanEntryKind.RegularFile) && (WasEmptied(stored, entry) || HasStoredFigures(stored, entry));

    // A file emptied in the UI is stored without a time.
    private static bool WasEmptied(DiskFile stored, ScanEntry entry) =>
        stored.ModificationTime == DateTimeOffset.MinValue && stored.ApparentSize == 0 && entry.ApparentSize == 0;

    // The database keeps whole seconds, and no size for a hard link that is counted elsewhere.
    private static bool HasStoredFigures(DiskFile stored, ScanEntry entry) =>
        stored.ModificationTime.ToUnixTimeSeconds() == entry.ModificationTime.ToUnixTimeSeconds()
        && (stored.ApparentSize == entry.ApparentSize || (stored.ApparentSize == 0 && stored.Inode is not null));
}
