using Snip.Eza.Metadata;

namespace Snip.Eza.Sorting;

/// <summary>
/// Orders a directory's entries as eza 0.23.5 does. The sort is stable: entries that tie on the field keep the
/// order the directory gave. <c>-r</c> reverses the comparison, not the list, so ties still keep that order, and
/// directory grouping is applied after it and is not reversed.
/// </summary>
public static class EzaEntrySorter
{
    private static readonly EntryKind[] TypeOrder =
    [
        EntryKind.Directory,
        EntryKind.File,
        EntryKind.Symlink,
        EntryKind.Pipe,
        EntryKind.Socket,
        EntryKind.CharacterDevice,
        EntryKind.BlockDevice,
    ];

    /// <summary>Returns <paramref name="entries"/> in eza's order for <paramref name="options"/>.</summary>
    /// <param name="entries">The entries, in the order the directory gave them.</param>
    /// <param name="options">The sorting options.</param>
    /// <returns>The entries in order.</returns>
    public static IReadOnlyList<EzaEntry> Sort(IEnumerable<EzaEntry> entries, EzaSortOptions options)
    {
        IComparer<EzaEntry> comparer = Comparers[options.Field];
        IEnumerable<EzaEntry> sorted = options.Reverse
            ? entries.OrderDescending(comparer)
            : entries.Order(comparer);
        return options.Grouping switch
        {
            DirectoryGrouping.First => [.. sorted.OrderBy(entry => entry.GroupsAsDirectory ? 0 : 1)],
            DirectoryGrouping.Last => [.. sorted.OrderBy(entry => entry.GroupsAsDirectory ? 1 : 0)],
            _ => [.. sorted],
        };
    }

    /// <summary>Returns the extension <c>ext</c> sorts by: after the last dot, or null for a directory or a name without one.</summary>
    /// <param name="entry">The entry.</param>
    /// <returns>The extension, or null.</returns>
    internal static string? ExtensionOf(EzaEntry entry)
    {
        int dot = entry.Name.LastIndexOf('.');
        return entry.IsDirectory || dot < 0 ? null : entry.Name[(dot + 1)..];
    }

    private static readonly Dictionary<SortField, IComparer<EzaEntry>> Comparers = new()
    {
        [SortField.NameCaseSensitive] = ByName(NaturalNameComparer.CaseSensitive, entry => entry.Name),
        [SortField.NameIgnoringLeadingDot] = ByName(NaturalNameComparer.IgnoringCase, WithoutLeadingDot),
        [SortField.NameCaseSensitiveIgnoringLeadingDot] = ByName(NaturalNameComparer.CaseSensitive, WithoutLeadingDot),
        [SortField.Size] = Comparer<EzaEntry>.Create((x, y) => x.Metadata.Length.CompareTo(y.Metadata.Length)),
        [SortField.Extension] = ByExtension(NaturalNameComparer.IgnoringCase),
        [SortField.ExtensionCaseSensitive] = ByExtension(NaturalNameComparer.CaseSensitive),
        [SortField.Modified] = ByTime(TimeField.Modified),
        [SortField.Age] = Comparer<EzaEntry>.Create((x, y) => ByTime(TimeField.Modified).Compare(y, x)),
        [SortField.Changed] = ByTime(TimeField.Changed),
        [SortField.Accessed] = ByTime(TimeField.Accessed),
        [SortField.Created] = ByTime(TimeField.Created),
        [SortField.Type] = Comparer<EzaEntry>.Create(CompareType),
        [SortField.Inode] = Comparer<EzaEntry>.Create((x, y) => (x.Metadata.Inode ?? 0).CompareTo(y.Metadata.Inode ?? 0)),
        [SortField.None] = Comparer<EzaEntry>.Create((_, _) => 0),
        [SortField.Name] = ByName(NaturalNameComparer.IgnoringCase, entry => entry.Name),
    };

    private static string WithoutLeadingDot(EzaEntry entry) =>
        entry.Name.StartsWith('.') ? entry.Name[1..] : entry.Name;

    private static IComparer<EzaEntry> ByName(NaturalNameComparer names, Func<EzaEntry, string> key) =>
        Comparer<EzaEntry>.Create((x, y) => names.Compare(key(x), key(y)));

    private static IComparer<EzaEntry> ByExtension(NaturalNameComparer names) =>
        Comparer<EzaEntry>.Create((x, y) =>
        {
            int extension = CompareExtensions(ExtensionOf(x), ExtensionOf(y));
            return extension != 0 ? extension : names.Compare(x.Name, y.Name);
        });

    private static int CompareExtensions(string? x, string? y)
    {
        if (x is null || y is null)
        {
            return (x is null ? 0 : 1) - (y is null ? 0 : 1);
        }

        return NaturalNameComparer.IgnoringCase.Compare(x, y);
    }

    private static IComparer<EzaEntry> ByTime(TimeField field) =>
        Comparer<EzaEntry>.Create((x, y) =>
            (x.Metadata.Timestamp(field) ?? DateTimeOffset.MinValue).CompareTo(y.Metadata.Timestamp(field) ?? DateTimeOffset.MinValue));

    private static int CompareType(EzaEntry x, EzaEntry y)
    {
        int kind = Array.IndexOf(TypeOrder, x.Metadata.Kind).CompareTo(Array.IndexOf(TypeOrder, y.Metadata.Kind));
        return kind != 0 ? kind : NaturalNameComparer.CaseSensitive.Compare(x.Name, y.Name);
    }
}
