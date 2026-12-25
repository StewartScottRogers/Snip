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
    public bool IsMatch(FilterEntry entry)
    {
        ArgumentNullException.ThrowIfNull(entry);
        return MatchesName(entry.Name, entry.SearchedPath) && MatchesTypeAndOwner(entry) && MatchesSizeAndTime(entry);
    }

    /// <summary>Whether an entry meets the filters fd asks first, which need nothing read: the patterns and the extension.</summary>
    /// <param name="name">The entry's file name.</param>
    /// <param name="searchedPath">The whole path the patterns are matched against, or null to match them against <paramref name="name"/>.</param>
    public bool MatchesName(string name, string? searchedPath)
    {
        string searched = searchedPath ?? name;
        return Patterns.All(pattern => pattern.IsMatch(searched)) && (Extensions is null || Extensions.IsMatch(name));
    }

    /// <summary>Whether <paramref name="entry"/> meets the filters fd asks between the name and the size: type and owner.</summary>
    /// <param name="entry">The entry; its length need not have been read.</param>
    public bool MatchesTypeAndOwner(FilterEntry entry)
    {
        ArgumentNullException.ThrowIfNull(entry);
        return (Types is null || Types.IsMatch(entry)) && (Owner is null || Owner.IsMatch(entry));
    }

    /// <summary>Whether <paramref name="entry"/> meets every size and time constraint.</summary>
    /// <param name="entry">The entry, with its length and last write time read.</param>
    public bool MatchesSizeAndTime(FilterEntry entry)
    {
        ArgumentNullException.ThrowIfNull(entry);
        return Sizes.All(size => size.IsSatisfiedBy(entry)) && Times.All(time => time.IsSatisfiedBy(entry));
    }
}
