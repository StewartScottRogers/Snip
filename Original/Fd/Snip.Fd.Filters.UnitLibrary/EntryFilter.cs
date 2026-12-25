namespace Snip.Fd.Filters;

/// <summary>
/// All of fd's entry filters together: an entry is kept only when it meets every filter given. A
/// filter left null, or a constraint list left empty, keeps every entry.
/// </summary>
public sealed class EntryFilter
{
    /// <summary>The search patterns, each matched against the entry's file name, or its whole path when that is searched; an entry must match them all.</summary>
    public IReadOnlyList<NamePattern> Patterns { get; init; } = [];

    /// <summary>The <c>-e</c> filter.</summary>
    public ExtensionFilter? Extensions { get; init; }

    /// <summary>The <c>-t</c> filter.</summary>
    public TypeFilter? Types { get; init; }

    /// <summary>Every <c>-S</c> constraint.</summary>
    public IReadOnlyList<SizeConstraint> Sizes { get; init; } = [];

    /// <summary>Every <c>--changed-within</c> and <c>--changed-before</c> constraint.</summary>
    public IReadOnlyList<TimeConstraint> Times { get; init; } = [];

    /// <summary>The <c>-o</c> filter.</summary>
    public OwnerFilter? Owner { get; init; }

    /// <summary>Whether <paramref name="entry"/> meets every filter.</summary>
    /// <param name="entry">The entry.</param>
    public bool IsMatch(FilterEntry entry) => MatchesNameTypeAndOwner(entry) && MatchesSizeAndTime(entry);

    /// <summary>Whether <paramref name="entry"/> meets the filters fd asks before the size: name, extension, type and owner.</summary>
    /// <param name="entry">The entry; its length need not have been read.</param>
    public bool MatchesNameTypeAndOwner(FilterEntry entry)
    {
        ArgumentNullException.ThrowIfNull(entry);
        return MatchesPatternsAndExtension(entry) && MatchesTypeAndOwner(entry);
    }

    /// <summary>Whether <paramref name="entry"/> meets every size and time constraint.</summary>
    /// <param name="entry">The entry, with its length and last write time read.</param>
    public bool MatchesSizeAndTime(FilterEntry entry)
    {
        ArgumentNullException.ThrowIfNull(entry);
        return Sizes.All(size => size.IsSatisfiedBy(entry)) && Times.All(time => time.IsSatisfiedBy(entry));
    }

    private bool MatchesPatternsAndExtension(FilterEntry entry)
    {
        string searched = entry.SearchedPath ?? entry.Name;
        return Patterns.All(pattern => pattern.IsMatch(searched)) && (Extensions is null || Extensions.IsMatch(entry.Name));
    }

    private bool MatchesTypeAndOwner(FilterEntry entry) =>
        (Types is null || Types.IsMatch(entry)) && (Owner is null || Owner.IsMatch(entry));
}
