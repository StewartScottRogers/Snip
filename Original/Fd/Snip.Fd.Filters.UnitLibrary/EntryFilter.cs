namespace Snip.Fd.Filters;

/// <summary>
/// All of fd's entry filters together: an entry is kept only when it meets every filter given. A
/// filter left null, or a constraint list left empty, keeps every entry.
/// </summary>
public sealed class EntryFilter
{
    /// <summary>The search pattern, matched against the entry's file name.</summary>
    public NamePattern? Pattern { get; init; }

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
        return MatchesName(entry.Name) && MatchesType(entry) && MatchesSizeAndTime(entry);
    }

    private bool MatchesName(string name) =>
        (Pattern is null || Pattern.IsMatch(name)) && (Extensions is null || Extensions.IsMatch(name));

    private bool MatchesType(FilterEntry entry) =>
        (Types is null || Types.IsMatch(entry)) && (Owner is null || Owner.IsMatch(entry));

    private bool MatchesSizeAndTime(FilterEntry entry) =>
        Sizes.All(size => size.IsSatisfiedBy(entry)) && Times.All(time => time.IsSatisfiedBy(entry));
}
