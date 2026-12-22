using Snip.Fzf.Options;
using Snip.Fzf.Session.Items;

namespace Snip.Fzf.Session.Matching;

/// <summary>One search for <see cref="FzfMatcher"/>, as fzf 0.76.0's <c>MatchRequest</c> (<c>src/matcher.go</c>).</summary>
/// <param name="Items">The stable view of the items to search.</param>
/// <param name="QueryText">The query as typed.</param>
public sealed record FzfMatchRequest(FzfItemSnapshot Items, string QueryText)
{
    /// <summary>Gets the stable view of the items to search.</summary>
    public FzfItemSnapshot Items { get; init; } = Items ?? throw new ArgumentNullException(nameof(Items));

    /// <summary>Gets the query as typed.</summary>
    public string QueryText { get; init; } = QueryText ?? throw new ArgumentNullException(nameof(QueryText));

    /// <summary>Gets a value indicating whether matches are ranked; starts as <c>--sort</c> and <c>toggle-sort</c> flips it.</summary>
    public bool Sort { get; init; } = Items.Settings.Sort;

    /// <summary>Gets a value indicating whether every record has been read, so the result is the final one for this query.</summary>
    public bool IsFinal { get; init; }

    /// <summary>
    /// Gets a value indicating whether searching is paused (<c>--disabled</c>, <c>disable-search</c>): the query typed
    /// is ignored and the matcher searches again with the last query it searched while searching was on, at first none.
    /// </summary>
    public bool SearchPaused { get; init; }

    /// <summary>Gets the fields the query is matched on when <c>change-nth</c> changed them, or <see langword="null"/> for the matcher's own; a change needs a new <see cref="Revision"/>.</summary>
    public IReadOnlyList<FzfFieldRange>? Nth { get; init; }

    /// <summary>Gets the revision of the items; a new revision clears the matcher's caches.</summary>
    public FzfRevision Revision { get; init; }
}
