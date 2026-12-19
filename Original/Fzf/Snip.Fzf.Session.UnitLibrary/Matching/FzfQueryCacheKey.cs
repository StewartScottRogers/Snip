using Snip.Fzf.Query;

namespace Snip.Fzf.Session.Matching;

/// <summary>
/// The key a query's matches are cached under and whether they may be cached, as fzf 0.76.0's <c>BuildPattern</c> and
/// <c>buildCacheKey</c> (<c>src/pattern.go</c>) decide them.
/// </summary>
/// <param name="Key">The text of every term set that is one plain term, joined by tabs; every item a longer key's query matches, its prefix's and suffix's queries match too.</param>
/// <param name="IsCacheable">Whether the matches may be stored under <paramref name="Key"/>: every term set is one term, not inverse, fuzzy (exact under <c>--exact</c>).</param>
internal readonly record struct FzfQueryCacheKey(string Key, bool IsCacheable)
{
    /// <summary>Builds the key of a parsed query.</summary>
    /// <param name="query">The query.</param>
    /// <param name="fuzzy">Whether plain terms are fuzzy, <see langword="false"/> under <c>--exact</c>.</param>
    /// <returns>The key.</returns>
    public static FzfQueryCacheKey For(FzfQuery query, bool fuzzy)
    {
        FzfQueryTermKind plainKind = fuzzy ? FzfQueryTermKind.Fuzzy : FzfQueryTermKind.Exact;
        bool isCacheable = query.TermSets.All(termSet => termSet.Count == 1 && !termSet[0].Inverse && termSet[0].Kind == plainKind);
        IEnumerable<string> keyTerms = query.TermSets
            .Where(termSet => termSet.Count == 1 && !termSet[0].Inverse && (fuzzy || termSet[0].Kind == FzfQueryTermKind.Exact))
            .Select(termSet => termSet[0].Text);
        return new FzfQueryCacheKey(string.Join('\t', keyTerms), isCacheable);
    }
}
