namespace Snip.Gdu.Report.Json;

/// <summary>
/// What an imported directory's own entry says about it, as gdu's parseDirectoryMetadata reads it: the totals
/// <c>gdu_asize</c>, <c>gdu_dsize</c> and <c>items</c>, its own disk usage <c>dsize</c>, its time and its read error.
/// An export gdu wrote without totals carries them in <c>asize</c> and <c>dsize</c>, its own usage then left to
/// what the total holds beyond the entries.
/// </summary>
internal sealed record ImportedDirectoryStats(
    long? Size,
    long? Usage,
    long? ItemCount,
    long OwnUsage,
    bool OwnUsageInTotal,
    DateTimeOffset ModificationTime,
    bool ReadError)
{
    public static ImportedDirectoryStats Read(Dictionary<string, object?> map, bool byGdu)
    {
        long? size = ImportedNumbers.Integer(map, "gdu_asize");
        long? usage = ImportedNumbers.Integer(map, "gdu_dsize");
        long? ownUsage = ImportedNumbers.Integer(map, "dsize");
        return byGdu && size is null && usage is null ? FromSizes(map, ownUsage) : FromTotals(map, size, usage, ownUsage);
    }

    /// <summary>Tells whether the directory keeps the totals it was written with: it has all three, no entries, and is not the placeholder of an empty directory.</summary>
    public bool KeepsTotals(int entryCount, long ownUsage) => entryCount == 0 && HasAllTotals() && !IsEmptyPlaceholder(ownUsage);

    private static ImportedDirectoryStats FromSizes(Dictionary<string, object?> map, long? total) =>
        new(ImportedNumbers.Integer(map, "asize"), total, ImportedNumbers.Integer(map, "items"), 0, total.HasValue, ImportedNumbers.ModificationTime(map), IsReadError(map));

    private static ImportedDirectoryStats FromTotals(Dictionary<string, object?> map, long? size, long? usage, long? ownUsage) =>
        new(size, usage, ImportedNumbers.Integer(map, "items"), ownUsage.GetValueOrDefault(), false, ImportedNumbers.ModificationTime(map), IsReadError(map));

    private static bool IsReadError(Dictionary<string, object?> map) => map.GetValueOrDefault("read_error") is true;

    private bool HasAllTotals() => Size.HasValue && Usage.HasValue && ItemCount.HasValue;

    private bool IsEmptyPlaceholder(long ownUsage) =>
        Size.GetValueOrDefault() == Scanner.DiskDirectory.EmptyDirectoryApparentSize && Usage.GetValueOrDefault() == ownUsage && ItemCount.GetValueOrDefault() == 1;
}
